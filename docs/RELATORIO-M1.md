# Relatório Técnico — M1: Fundação e Arquitetura (EcoTrack .NET 8)

**Data de conclusão**: 2026-12-07  
**Workspace**: `c:\Users\Desktop\Desktop\Ecotrack-FIAP`  
**Decisão para M2**: **GO**

---

## 1. Resumo Executivo

A etapa **M1 — Fundação e Arquitetura** do projeto acadêmico **EcoTrack-DotNet8** (FIAP — Análise e Desenvolvimento de Sistemas) foi concluída e validada integralmente. A solução .NET 8 com arquitetura MVVM adaptada para API REST foi estruturada, as seis entidades de domínio ESG e suas configurações Fluent API foram implementadas, o SQL Server 2022 Developer foi inicializado em container Docker dedicado com persistência e healthcheck, a migration inicial `20261207204040_InitialCreate` foi gerada e aplicada em banco real, o seed demonstrativo idempotente foi persistido com coerência matemática verificada, a API e o Swagger foram validados tanto localmente quanto em container Docker multi-stage, e a documentação de continuidade para M2–M5 foi produzida.

---

## 2. Tecnologias e Versões Efetivamente Utilizadas

| Componente | Versão |
| :--- | :--- |
| .NET SDK | `8.0.428` (`global.json` com `rollForward: latestFeature`) |
| ASP.NET Core / .NET Runtime | `8.0.34` |
| Microsoft.EntityFrameworkCore | `8.0.34` |
| Microsoft.EntityFrameworkCore.SqlServer | `8.0.34` |
| Microsoft.EntityFrameworkCore.Design | `8.0.34` |
| Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore | `8.0.34` |
| Swashbuckle.AspNetCore | `6.6.2` |
| dotnet-ef (ferramenta local `.config/dotnet-tools.json`) | `8.0.34` |
| xunit / xunit.runner.visualstudio | `2.5.3` / `2.5.3` |
| Microsoft.NET.Test.Sdk | `17.8.0` |
| coverlet.collector | `6.0.0` |
| SQL Server Docker Image | `mcr.microsoft.com/mssql/server:2022-latest` (Developer) |
| Docker / Docker Compose | `28.5.1` / `v2.40.0-desktop.1` |
| Git | `2.56.1.windows.2` |

---

## 3. Quality Gates da M1

| Gate | Descrição | Status | Evidência Real |
| :---: | :--- | :---: | :--- |
| **G01** | SDK .NET 8 disponível | **PASS** | `dotnet --info`: SDK `8.0.428`, ASP.NET Core Runtime `8.0.34`. |
| **G02** | Solução e projetos criados | **PASS** | `EcoTrack.sln`, `src/EcoTrack.API/EcoTrack.API.csproj`, `tests/EcoTrack.Tests/EcoTrack.Tests.csproj` (com referência para `EcoTrack.API`). |
| **G03** | Estrutura arquitetural estabelecida | **PASS** | Pastas `Controllers/`, `Models/`, `ViewModels/`, `Services/`, `Repositories/`, `Interfaces/`, `Data/`, `Migrations/`, `Middlewares/`, `Security/`, `docs/`, `postman/` criadas e documentadas. |
| **G04** | Restauração das dependências NuGet | **PASS** | `dotnet restore EcoTrack.sln` concluído com código de saída `0`. |
| **G05** | Compilação sem erros | **PASS** | `dotnet build EcoTrack.sln --no-restore`: `0 Aviso(s)`, `0 Erro(s)`; `dotnet test EcoTrack.sln`: `1/1` aprovado. |
| **G06** | SQL Server inicializado e saudável | **PASS** | `docker compose up -d sqlserver --wait`: container `ecotrack-sqlserver` em estado `Up (healthy)` na porta `127.0.0.1:14333->1433/tcp`, volume `ecotrack_sqlserver_data`. |
| **G07** | Conectividade real entre API e SQL Server | **PASS** | `GET http://localhost:5080/health` retornou `HTTP 200` com `status: "Healthy"` para os checks `api` e `sqlserver` (local e em container). |
| **G08** | Migration inicial gerada e aplicada | **PASS** | `20261207204040_InitialCreate` + `EcoTrackDbContextModelSnapshot.cs` gerados e aplicados em `EcoTrackDB`; validado via `sqlcmd` em `dbo.__EFMigrationsHistory`, 6 tabelas, 5 FKs (`NO_ACTION`), 6 check constraints e 15 índices `IX_*`. |
| **G09** | Dados demonstrativos persistidos corretamente | **PASS** | `sqlcmd` confirmou `PontosColeta=5`, `TiposResiduo=6`, `DepositosResiduo=9`, `ColetasResiduo=5`, `AlertasAmbientais=4`, `Usuarios=0`; diferença entre `QuantidadeArmazenadaKg` e `SUM(Depositos)-SUM(Coletas)` igual a `0.00` em todos os 5 pontos; idempotência confirmada no log da segunda inicialização. |
| **G10** | API iniciada e Swagger acessível | **PASS** | `GET http://localhost:5080/swagger/index.html` (`HTTP 200`), `GET http://localhost:5080/swagger/v1/swagger.json` (`HTTP 200`, título `EcoTrack API`) e `GET http://localhost:5080/api/status` (`HTTP 200`). |
| **G11** | Dockerfile criado e build validado | **PASS** | `docker compose up -d --build api` concluiu build multi-stage da imagem `ecotrack-api:m1` com imagens oficiais `mcr.microsoft.com/dotnet/sdk:8.0` e `aspnet:8.0` e iniciou o container `ecotrack-api` respondendo `HTTP 200`. |
| **G12** | Documentação e estrutura de continuidade preparadas | **PASS** | `README.md`, `docs/ARQUITETURA.md`, `docs/BANCO-DE-DADOS.md`, `docs/REGRAS-DE-NEGOCIO.md`, `docs/ENDPOINTS.md`, `docs/RELATORIO-M1.md` e `docs/CONTINUIDADE-M4-M5.md` criados. |

---

## 4. URLs Locais Validadas

- **Swagger UI**: `http://localhost:5080/swagger`
- **Swagger OpenAPI JSON**: `http://localhost:5080/swagger/v1/swagger.json`
- **Healthcheck completo (API + SQL Server)**: `http://localhost:5080/health`
- **Healthcheck liveness**: `http://localhost:5080/health/live`
- **Healthcheck readiness (DB)**: `http://localhost:5080/health/ready`
- **Status operacional M1**: `http://localhost:5080/api/status`

---

## 5. Pendências, Riscos e Mitigações para M2/M3

- **Endpoints de negócio ESG** (`/api/pontos-coleta`, `/api/residuos`, `/api/coletas`, `/api/alertas`, `/api/indicadores`): fora do escopo da M1, prontos para implementação na M2.
- **Autenticação JWT Bearer e usuários autenticáveis**: entidade `Usuario` já persistida, porém sem seed de usuário na M1 (reservado à M3 com hash seguro de senha).
- **Concorrência em depósitos/coletas simultâneos**: mitigado estruturalmente por `PontoColeta.RowVersion` (`rowversion`); na M2/M3 será necessário tratar `DbUpdateConcurrencyException` (HTTP 409) no middleware global.
- **Execução da API em container após reset de volume**: caso o volume `ecotrack_sqlserver_data` seja recriado do zero, lembrar de reaplicar `dotnet tool run dotnet-ef database update` antes de consumir os endpoints.
