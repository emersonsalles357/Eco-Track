using EcoTrack.API.Data;
using EcoTrack.API.Models;
using EcoTrack.API.Security;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EcoTrack.Tests.Integration;

/// <summary>
/// Sobe a API completa em memória (pipeline, JWT e RBAC reais), trocando apenas o SQL Server por um banco InMemory isolado por instância.
/// </summary>
public sealed class EcoTrackApiFactory : WebApplicationFactory<Program>
{
    // Chave exclusiva de teste: >= 32 bytes, sem placeholders conhecidos e com variedade de caracteres suficiente.
    private const string TestSigningKey = "Ec0Track-Integration-Tests-Key-9f2A7x!Qz3Lm8Vb";

    private readonly string _databaseName = $"ecotrack-tests-{Guid.NewGuid():N}";

    public EcoTrackApiFactory()
    {
        // Program.cs lê a configuração ao criar o builder, antes de a configuração do WebApplicationFactory ser aplicada.
        // Variáveis de ambiente são lidas nesse ponto e são sobrescritas apenas pelo próprio processo de teste.
        Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection", "Server=unused;Database=unused;");
        Environment.SetEnvironmentVariable("Jwt__SigningKey", TestSigningKey);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Ambiente Testing: sem Swagger e sem seed demonstrativo.
        builder.UseEnvironment("Testing");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<EcoTrackDbContext>>();
            services.AddDbContext<EcoTrackDbContext>(options => options.UseInMemoryDatabase(_databaseName));
        });
    }

    /// <summary>
    /// Emite um JWT pelo serviço de produção. A validação é apenas por claims, então o usuário não precisa existir no banco.
    /// </summary>
    public string IssueToken(PerfilUsuario perfil)
    {
        var usuario = new Usuario
        {
            Id = 1,
            Nome = $"Usuario de teste {perfil}",
            Email = "teste@ecotrack.test",
            EmailNormalizado = "teste@ecotrack.test",
            PerfilAcesso = perfil
        };

        return Services.GetRequiredService<IJwtTokenService>().GenerateToken(usuario).AccessToken;
    }
}
