# Arquitetura — EcoTrack .NET 8 (M3.1)

## 1. Visão Geral

O **EcoTrack-DotNet8** é uma plataforma ESG completa em **.NET 8**, composta por:

1. **Back-end (`src/EcoTrack.API`)**: API RESTful em **ASP.NET Core 8**, **Entity Framework Core 8** e **SQL Server 2022** voltada ao tema ESG de **gestão de resíduos e reciclagem**, estruturada sobre **MVVM adaptado para API REST** combinado com Services, Repositories, camada dedicada de Segurança (`Security/`) e Middlewares (`Middlewares/`).
2. **Front-end (`src/EcoTrack.Web`)**: aplicação web SPA em **Blazor WebAssembly (.NET 8)** hospedada na **mesma origem** da API (`http://localhost:5080/`), estruturada em **MVVM efetivo** (`Views/`, `ViewModels/`, `Models/`, `Components/`, `Layout/`, `Services/`, `Interfaces/`, `Security/`).

A API permanece como **única fonte de verdade** para regras de negócio ambientais, validações, persistência e autorização RBAC.

---

## 2. Adaptação do MVVM para API REST vs. MVC Tradicional

No **MVVM tradicional** (WPF, MAUI, aplicações gráficas), existe uma View *stateful* com *data binding* bidirecional, notificações `INotifyPropertyChanged` e comandos `ICommand`. Já no **MVC tradicional**, o Controller costuma coordenar diretamente modelos de domínio e views renderizadas no servidor (Razor/HTML).

Em uma **API RESTful stateless**, não há *data binding* de UI em memória. Ainda assim, o EcoTrack preserva a separação arquitetural real de cada camada do MVVM adaptado:

| Camada | Papel no EcoTrack | Implementação (M1–M3) |
| :--- | :--- | :--- |
| **Model** | Entidades persistidas, invariantes de domínio e exceções tipadas | `Models/` (`PontoColeta`, `TipoResiduo`, `DepositoResiduo`, `ColetaResiduo`, `AlertaAmbiental`, `Usuario`, `Exceptions/DomainExceptions.cs`) |
| **ViewModel** | **Estado de apresentação, validação de entrada, cálculos derivados e contratos HTTP** — nunca DTOs meramente passivos | `ViewModels/`: `PagedResultViewModel<T>` (`TotalPages`, `HasPreviousPage`, `HasNextPage`), `PaginationQueryViewModel` (validação contra overflow de `Skip`), `PontoColetaViewModel` (`CapacidadeDisponivelKg`, `PercentualOcupacao`, `SituacaoOperacional`), `AuthViewModels` (`LoginRequestViewModel`, `LoginResponseViewModel`, `UsuarioAutenticadoViewModel`), `Validation/DecimalValidationAttributes.cs` |
| **View (HTTP/JSON)** | Representação RESTful, roteamento, status HTTP, políticas RBAC e documentação OpenAPI | `Controllers/` (`AuthController`, `PontosColetaController`, `TiposResiduoController`, `ResiduosController`, `ColetasController`, `AlertasController`, `IndicadoresController`, `StatusController`) — **zero lógica de negócio nos controllers** |

### Limitações Conhecidas da Adaptação

- Não há *two-way data binding* nem eventos reativos (`INotifyPropertyChanged`), pois o protocolo HTTP é *stateless* (requisição/resposta).
- A sincronização entre estado do cliente e servidor ocorre por contratos JSON versionáveis, políticas de validação (`UnmappedMemberHandling.Disallow`) e códigos HTTP semânticos (`200`, `201`, `400`, `401`, `403`, `404`, `409`, `429`, `500`).

---

## 3. Camadas de Negócio, Persistência e Segurança

- **`Interfaces/`**: `IRepositories.cs` (incluindo `IUsuarioRepository`) e `IServices.cs` (incluindo `IAuthService`) para inversão de dependência e testabilidade unitária em M4.
- **`Services/`**: regras de negócio ESG (RN01–RN06), `AuthService` (verificação PBKDF2, rehash automático e emissão JWT), validação de pré-condições, orquestração transacional (`CreateExecutionStrategy` + `BeginTransactionAsync`), captura de `DbUpdateConcurrencyException` e logs estruturados de auditoria com identidade do usuário autenticado.
- **`Repositories/`**: consultas otimizadas em EF Core 8 (`AsNoTracking`, projeções `Select` para ViewModels, `CountAsync`, `SumAsync`, `Skip`/`Take` no SQL Server e `CancellationToken`).
- **`Data/`**: `EcoTrackDbContext` (com `ValueConverter` UTC), configurações Fluent API (`Data/Configurations/`), `EcoTrackDbContextFactory` e `SeedData` idempotente (com seed de usuários demonstrativos restrito a `Development`).
- **`Security/`**:
  - `JwtOptions.cs` + `JwtOptionsValidator`: opções fortemente tipadas com validação *fail-fast* (`ValidateOnStart`).
  - `JwtTokenService.cs`: emissão de JWT `HS256` com claims mínimas (`sub`, `email`, `name`, `role`, `jti`, `iat`).
  - `EcoTrackRoles.cs`: constantes de roles (`Admin`, `Operador`), políticas RBAC (`OperacaoEsg`, `SomenteAdmin`) e rate limit (`LoginRateLimit`).
  - `EmailNormalizer.cs`: normalização determinística de e-mails (`Trim().ToUpperInvariant()`).
  - `CurrentUserAccessor.cs`: acesso seguro a `UserId`, `Role` e `TraceId` da requisição atual.
  - `ProblemDetailsResponseHelper.cs`: padronização RFC 7807 para `401`, `403`, `429` e exceções globais.
- **`Middlewares/`**:
  - `GlobalExceptionHandler.cs` (`IExceptionHandler` nativo do ASP.NET Core 8): mapeia exceções de domínio, concorrência e falhas inesperadas para RFC 7807 sem vazar dados internos.
  - `RequestCorrelationMiddleware.cs`: cabeçalho `X-Correlation-Id` sincronizado com `traceId` + cabeçalhos de segurança HTTP (`nosniff`, `DENY`, `no-referrer`, `Cache-Control: no-store`).

---

## 4. Arquitetura MVVM do Front-end (`src/EcoTrack.Web`)

Na camada visual (`EcoTrack.Web`), o padrão **MVVM** opera de forma efetiva com separação clara entre apresentação, estado/comandos e contratos de dados:

| Camada | Diretório | Papel |
| :--- | :--- | :--- |
| **View** | `Views/`, `Components/`, `Layout/` | Componentes Razor (`.razor`) declarativos, sem chamadas diretas a `HttpClient`, vinculados aos ViewModels via `StateChanged` |
| **ViewModel** | `ViewModels/` | `ViewModelBase`, `LoginViewModel`, `DashboardViewModel`, `PontosColetaViewModel`, `ResiduosViewModel`, `ColetasViewModel`, `AlertasViewModel`, `ApiDocsViewModel` — gerenciam estado de tela, filtros, paginação, validações de formulário, proteção contra duplo envio e orquestração assíncrona |
| **Model** | `Models/` | Contratos fortemente tipados espelhando os ViewModels JSON da `EcoTrack.API` e modelos de estado de UI/sessão |
| **Services / Security** | `Services/`, `Interfaces/`, `Security/` | Clientes HTTP mesma-origem (`ApiHttpClientBase` + serviços por domínio), `InMemorySessionStore` (JWT apenas em RAM), `EcoTrackAuthStateProvider`, `JwtAuthorizationMessageHandler`, `ChartJsInteropService`, `ThemeService` e `ToastService` |

---

## 5. Ordem do Pipeline HTTP (ASP.NET Core 8 — Mesma Origem)

```text
Request
  -> UseExceptionHandler (GlobalExceptionHandler / RFC 7807)
  -> RequestCorrelationMiddleware (X-Correlation-Id + Security Headers)
  -> [Development only] UseSwagger / UseSwaggerUI (Bearer Authorize)
  -> UseBlazorFrameworkFiles + UseDefaultFiles + UseStaticFiles (Shell SPA e ativos locais)
  -> UseRouting
  -> UseRateLimiter (LoginRateLimit: 5 req/min por RemoteIpAddress)
  -> UseAuthentication (JWT Bearer HS256)
  -> UseAuthorization (FallbackPolicy + RBAC OperacaoEsg / SomenteAdmin)
  -> MapControllers + MapHealthChecks (AllowAnonymous)
  -> MapFallbackToFile (restrito por regex: exclui /api, /swagger, /health e /_framework)
Response
```

Consulte [SEGURANCA.md](SEGURANCA.md), [FRONTEND.md](FRONTEND.md) e [DESIGN-SYSTEM.md](DESIGN-SYSTEM.md) para detalhes completos.
