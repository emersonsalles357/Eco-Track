using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using EcoTrack.API.Data;
using EcoTrack.API.Interfaces;
using EcoTrack.API.Middlewares;
using EcoTrack.API.Models;
using EcoTrack.API.Repositories;
using EcoTrack.API.Security;
using EcoTrack.API.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "A connection string 'ConnectionStrings:DefaultConnection' não foi configurada. " +
        "Defina via variável de ambiente 'ConnectionStrings__DefaultConnection' ou arquivo de configuração local.");
}

// Configurações fortemente tipadas com validação obrigatória na inicialização (fail-fast)
builder.Services.AddSingleton<IValidateOptions<JwtOptions>, JwtOptionsValidator>();
builder.Services.AddOptions<JwtOptions>()
    .BindConfiguration(JwtOptions.SectionName)
    .ValidateOnStart();

builder.Services.Configure<LoginRateLimitOptions>(
    builder.Configuration.GetSection(LoginRateLimitOptions.SectionName));

builder.Services.Configure<PasswordHasherOptions>(options =>
{
    options.CompatibilityMode = PasswordHasherCompatibilityMode.IdentityV3;
    options.IterationCount = 210_000;
});

builder.Services.AddHttpContextAccessor();

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        options.JsonSerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
    })
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var problem = new ValidationProblemDetails(context.ModelState)
            {
                Type = ProblemDetailsResponseHelper.GetDefaultTypeUri(StatusCodes.Status400BadRequest),
                Title = "Dados de entrada inválidos",
                Status = StatusCodes.Status400BadRequest,
                Detail = "Um ou mais parâmetros enviados não atendem às regras de validação.",
                Instance = context.HttpContext.Request.Path
            };
            problem.Extensions["traceId"] = context.HttpContext.TraceIdentifier;

            return new BadRequestObjectResult(problem)
            {
                ContentTypes = { "application/problem+json; charset=utf-8" }
            };
        };
    });

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = ctx =>
    {
        ctx.ProblemDetails.Extensions["traceId"] = ctx.HttpContext.TraceIdentifier;
    };
});

// Autenticação JWT Bearer (HS256, validação estrita de assinatura, issuer, audience e lifetime)
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
}).AddJwtBearer();

builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtOptions>, IHostEnvironment, ILoggerFactory>((options, jwtOptionsAccessor, env, loggerFactory) =>
    {
        var jwt = jwtOptionsAccessor.Value;
        var logger = loggerFactory.CreateLogger("EcoTrack.API.Security.JwtBearer");

        options.MapInboundClaims = false;
        options.RequireHttpsMetadata = !env.IsDevelopment();
        options.SaveToken = false;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey.Trim())),
            ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
            RequireSignedTokens = true,
            RequireExpirationTime = true,
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(jwt.ClockSkewSeconds),
            NameClaimType = "name",
            RoleClaimType = "role"
        };

        options.Events = new JwtBearerEvents
        {
            OnAuthenticationFailed = context =>
            {
                logger.LogWarning(
                    "Falha na validação do token JWT: exceptionType={ExceptionType} path={Path} traceId={TraceId} timestampUtc={TimestampUtc}",
                    context.Exception.GetType().Name,
                    context.HttpContext.Request.Path.Value,
                    context.HttpContext.TraceIdentifier,
                    DateTime.UtcNow);
                return Task.CompletedTask;
            },
            OnChallenge = async context =>
            {
                context.HandleResponse();

                if (!context.Response.HasStarted)
                {
                    logger.LogWarning(
                        "Requisição não autenticada bloqueada (HTTP 401): method={Method} path={Path} traceId={TraceId} timestampUtc={TimestampUtc}",
                        context.HttpContext.Request.Method,
                        context.HttpContext.Request.Path.Value,
                        context.HttpContext.TraceIdentifier,
                        DateTime.UtcNow);

                    await ProblemDetailsResponseHelper.WriteAsync(
                        context.HttpContext,
                        StatusCodes.Status401Unauthorized,
                        "Não autenticado",
                        "Token de autenticação ausente, inválido ou expirado.");
                }
            },
            OnForbidden = async context =>
            {
                if (!context.Response.HasStarted)
                {
                    var userId = context.HttpContext.User?.FindFirst("sub")?.Value ?? "unknown";
                    var role = context.HttpContext.User?.FindFirst("role")?.Value ?? "none";

                    logger.LogWarning(
                        "Acesso negado por perfil insuficiente (HTTP 403): userId={UserId} role={Role} method={Method} path={Path} traceId={TraceId} timestampUtc={TimestampUtc}",
                        userId,
                        role,
                        context.HttpContext.Request.Method,
                        context.HttpContext.Request.Path.Value,
                        context.HttpContext.TraceIdentifier,
                        DateTime.UtcNow);

                    await ProblemDetailsResponseHelper.WriteAsync(
                        context.HttpContext,
                        StatusCodes.Status403Forbidden,
                        "Acesso negado",
                        "O perfil autenticado não possui permissão para executar esta operação.");
                }
            }
        };
    });

// Autorização RBAC com política padrão exigindo autenticação (exceções públicas declaradas explicitamente)
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();

    options.AddPolicy(EcoTrackPolicies.OperacaoEsg, policy =>
        policy.RequireAuthenticatedUser()
            .RequireRole(EcoTrackRoles.Admin, EcoTrackRoles.Operador));

    options.AddPolicy(EcoTrackPolicies.SomenteAdmin, policy =>
        policy.RequireAuthenticatedUser()
            .RequireRole(EcoTrackRoles.Admin));
});

// Rate Limiting nativo do ASP.NET Core para o endpoint de autenticação (em memória, cenário de instância única)
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddPolicy(RateLimitPolicies.Login, httpContext =>
    {
        var rateLimitConfig = httpContext.RequestServices
            .GetRequiredService<IOptions<LoginRateLimitOptions>>().Value;

        var permitLimit = Math.Max(1, rateLimitConfig.PermitLimit);
        var windowSeconds = Math.Max(1, rateLimitConfig.WindowSeconds);
        var queueLimit = Math.Max(0, rateLimitConfig.QueueLimit);

        // Não confia indiscriminadamente em X-Forwarded-For fornecido pelo cliente; usa RemoteIpAddress da conexão.
        var partitionKey = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permitLimit,
                Window = TimeSpan.FromSeconds(windowSeconds),
                QueueLimit = queueLimit,
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                AutoReplenishment = true
            });
    });

    options.OnRejected = async (context, cancellationToken) =>
    {
        var logger = context.HttpContext.RequestServices
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("EcoTrack.API.Security.RateLimiting");

        var retryAfterSeconds = 60;
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            retryAfterSeconds = Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds));
            context.HttpContext.Response.Headers.RetryAfter = retryAfterSeconds.ToString(CultureInfo.InvariantCulture);
        }

        logger.LogWarning(
            "Requisição rejeitada por Rate Limiting (HTTP 429): remoteIp={RemoteIp} method={Method} path={Path} retryAfterSeconds={RetryAfter} traceId={TraceId} timestampUtc={TimestampUtc}",
            context.HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            context.HttpContext.Request.Method,
            context.HttpContext.Request.Path.Value,
            retryAfterSeconds,
            context.HttpContext.TraceIdentifier,
            DateTime.UtcNow);

        await ProblemDetailsResponseHelper.WriteAsync(
            context.HttpContext,
            StatusCodes.Status429TooManyRequests,
            "Limite de requisições excedido",
            $"Muitas tentativas de autenticação em sequência. Aguarde {retryAfterSeconds} segundo(s) antes de tentar novamente.",
            cancellationToken);
    };
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "EcoTrack API",
        Version = "v1",
        Description = "API RESTful ESG para gestão de resíduos, pontos de coleta, depósitos, retiradas, alertas ambientais automáticos e indicadores de sustentabilidade, protegida por autenticação JWT Bearer e RBAC."
    });

    var securityScheme = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "Informe o token JWT obtido em POST /api/auth/login (apenas o token ou 'Bearer {token}').",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Reference = new OpenApiReference
        {
            Type = ReferenceType.SecurityScheme,
            Id = JwtBearerDefaults.AuthenticationScheme
        }
    };

    options.AddSecurityDefinition(JwtBearerDefaults.AuthenticationScheme, securityScheme);
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        { securityScheme, Array.Empty<string>() }
    });

    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath);
    }
});

builder.Services.AddDbContext<EcoTrackDbContext>(options =>
    options.UseSqlServer(connectionString, sqlOptions =>
    {
        sqlOptions.EnableRetryOnFailure(
            maxRetryCount: 3,
            maxRetryDelay: TimeSpan.FromSeconds(5),
            errorNumbersToAdd: null);
    }));

// Segurança e identidade
builder.Services.AddSingleton<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();
builder.Services.AddSingleton<IJwtTokenService, JwtTokenService>();
builder.Services.AddScoped<ICurrentUserAccessor, CurrentUserAccessor>();

// Repositórios
builder.Services.AddScoped<IPontoColetaRepository, PontoColetaRepository>();
builder.Services.AddScoped<ITipoResiduoRepository, TipoResiduoRepository>();
builder.Services.AddScoped<IDepositoRepository, DepositoRepository>();
builder.Services.AddScoped<IColetaRepository, ColetaRepository>();
builder.Services.AddScoped<IAlertaRepository, AlertaRepository>();
builder.Services.AddScoped<IIndicadoresRepository, IndicadoresRepository>();
builder.Services.AddScoped<IUsuarioRepository, UsuarioRepository>();

// Serviços de negócio
builder.Services.AddScoped<IPontoColetaService, PontoColetaService>();
builder.Services.AddScoped<ITipoResiduoService, TipoResiduoService>();
builder.Services.AddScoped<IResiduoService, ResiduoService>();
builder.Services.AddScoped<IColetaService, ColetaService>();
builder.Services.AddScoped<IAlertaService, AlertaService>();
builder.Services.AddScoped<IIndicadoresService, IndicadoresService>();
builder.Services.AddScoped<IAuthService, AuthService>();

builder.Services.AddHealthChecks()
    .AddCheck("api", () => HealthCheckResult.Healthy("API em execução."), tags: new[] { "live" })
    .AddDbContextCheck<EcoTrackDbContext>(
        name: "sqlserver",
        failureStatus: HealthStatus.Unhealthy,
        tags: new[] { "ready", "db" });

var app = builder.Build();

// Ordem recomendada do pipeline ASP.NET Core 8:
// 1. Tratamento global de exceções (IExceptionHandler)
app.UseExceptionHandler();

// 2. Correlação (X-Correlation-Id / traceId) e cabeçalhos de segurança HTTP
app.UseMiddleware<RequestCorrelationMiddleware>();

// 3. Swagger e seed demonstrativo exclusivamente em Development
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "EcoTrack API v1");
        options.RoutePrefix = "swagger";
    });

    // Aplica as migrations pendentes ao subir (somente Development), para que "docker compose up" crie o banco sem dotnet-ef.
    var applyMigrations = app.Configuration.GetValue("Database:ApplyMigrationsOnStartup", true);
    if (applyMigrations)
    {
        using var migrationScope = app.Services.CreateScope();
        var migrationDb = migrationScope.ServiceProvider.GetRequiredService<EcoTrackDbContext>();
        if (migrationDb.Database.IsRelational())
        {
            var migrationLogger = migrationScope.ServiceProvider.GetRequiredService<ILogger<Program>>();
            migrationLogger.LogInformation("Aplicando migrations pendentes do EF Core...");
            await migrationDb.Database.MigrateAsync();
        }
    }

    var seedEnabled = app.Configuration.GetValue<bool>("SeedData:Enabled");
    if (seedEnabled)
    {
        using var scope = app.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<EcoTrackDbContext>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<Usuario>>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        try
        {
            await SeedData.InitializeAsync(dbContext, logger);
            await SeedData.InitializeDemoUsersAsync(
                dbContext,
                passwordHasher,
                app.Configuration,
                app.Environment,
                logger);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Erro ao executar o seed demonstrativo na inicialização.");
        }
    }
}

// 4. Arquivos estáticos e recursos do front-end Blazor WebAssembly (mesma origem)
app.UseBlazorFrameworkFiles();
app.UseDefaultFiles();
app.UseStaticFiles();

// 5. Routing -> 6. Rate Limiting -> 7. Authentication -> 8. Authorization -> 9. Endpoints
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = WriteHealthResponseAsync
}).AllowAnonymous();

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("live"),
    ResponseWriter = WriteHealthResponseAsync
}).AllowAnonymous();

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready"),
    ResponseWriter = WriteHealthResponseAsync
}).AllowAnonymous();

// Fallback SPA exclusivo para rotas do front-end (nunca intercepta /api, /swagger, /health ou /_framework)
app.MapFallbackToFile(
    "{*path:regex(^(?!api(?:/|$)|swagger(?:/|$)|health(?:/|$)|_framework(?:/|$)).*)}",
    "index.html")
    .AllowAnonymous();

app.Run();

static Task WriteHealthResponseAsync(HttpContext context, HealthReport report)
{
    context.Response.ContentType = "application/json; charset=utf-8";

    var payload = new
    {
        status = report.Status.ToString(),
        timestampUtc = DateTime.UtcNow,
        totalDurationMs = Math.Round(report.TotalDuration.TotalMilliseconds, 2),
        checks = report.Entries.Select(entry => new
        {
            name = entry.Key,
            status = entry.Value.Status.ToString(),
            description = entry.Value.Status == HealthStatus.Healthy
                ? entry.Value.Description
                : "Falha na verificação de dependência.",
            durationMs = Math.Round(entry.Value.Duration.TotalMilliseconds, 2)
        })
    };

    return context.Response.WriteAsync(JsonSerializer.Serialize(payload, new JsonSerializerOptions
    {
        WriteIndented = true
    }));
}

public partial class Program { }
