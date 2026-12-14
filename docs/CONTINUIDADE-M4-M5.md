# Manual de Transferência e Continuidade — Etapas M4 e M5 (EcoTrack .NET 8)

Este manual permite que qualquer integrante da equipe execute o projeto **EcoTrack .NET 8** em outro computador do zero, implemente e valide a etapa **M4 (Testes xUnit e Postman)** e realize o empacotamento final da etapa **M5 (Entrega Acadêmica FIAP)**.

> **Divisão de responsabilidades**:
> - **M1 (Fundação e Arquitetura)**: concluída (`4a3a348`).
> - **M2 (API RESTful e Regras de Negócio ESG)**: concluída (`b68a9c1`).
> - **M3 (Segurança JWT, RBAC, Estabilidade e Transferência)**: concluída (`74043a7`).
> - **M3.1 (Front-end Blazor WebAssembly, UI/UX e Catálogo `GET /api/tipos-residuo`)**: implementada em branch isolada `feature/m3-1-frontend-uiux` (aguardando homologação visual do proprietário).
> - **M4 (Testes xUnit completos, Homologação e Coleção Postman)**: **responsabilidade dos demais integrantes**.
> - **M5 (Empacotamento nos 2 arquivos ZIP e Entrega Acadêmica)**: **responsabilidade dos demais integrantes**.

---

## 1. Preparação do Ambiente em Outro Computador (Passo a Passo)

### 1.1 Pré-requisitos

1. **Instalar o .NET 8 SDK** (não migrar para .NET 9+):
   - Baixar em <https://dotnet.microsoft.com/download/dotnet/8.0> (versão testada: `8.0.428`).
   - Confirmar no terminal: `dotnet --version`.
2. **Instalar o Docker Desktop** com suporte ao Docker Compose v2:
   - Baixar em <https://www.docker.com/products/docker-desktop/>.
   - Iniciar o Docker Desktop e confirmar: `docker --version` e `docker compose version`.
3. **Instalar Git** (opcional para edição colaborativa): `git --version`.

### 1.2 Configurar Variáveis de Ambiente (`.env`) e Usuários Demonstrativos

Na raiz do repositório (`Ecotrack-FIAP`), copie `.env.example` para `.env`:

```powershell
Copy-Item .env.example .env
```

Gere uma chave JWT aleatória (>= 256 bits / 32 bytes) no PowerShell:

```powershell
$b = New-Object byte[] 48
$r = [System.Security.Cryptography.RandomNumberGenerator]::Create()
$r.GetBytes($b)
[Convert]::ToBase64String($b)
```

Edite o arquivo `.env` (que é **ignorado pelo Git** e **não é copiado para a imagem Docker**) substituindo **todos os placeholders**:

- `SQLSERVER_SA_PASSWORD`: senha forte do SQL Server (mín. 8 caracteres, maiúscula, minúscula, número e símbolo).
- `JWT_SIGNING_KEY`: cole a chave aleatória gerada acima (sem palavras como `troque`, `example`, `default` ou `placeholder`).
- `DEMO_ADMIN_PASSWORD`: senha escolhida por você para o usuário demonstrativo Admin (mín. 12 caracteres e 8 caracteres distintos, sem palavras placeholder).
- `DEMO_OPERADOR_PASSWORD`: senha escolhida por você para o usuário demonstrativo Operador (mesmos critérios).

> **Como funcionam os usuários demonstrativos**:
> Exclusivamente quando `ASPNETCORE_ENVIRONMENT=Development` e `SEED_DATA_ENABLED=true`, ao iniciar a API, `SeedData.InitializeDemoUsersAsync` cria automaticamente (de forma idempotente e com hash PBKDF2-HMAC-SHA512) os usuários fictícios:
> - **`admin@ecotrack.example.test`** — Perfil `Admin` (senha de `DEMO_ADMIN_PASSWORD`).
> - **`operador@ecotrack.example.test`** — Perfil `Operador` (senha de `DEMO_OPERADOR_PASSWORD`).
>
> Caso deseje trocar as senhas posteriormente em um banco já populado, você pode remover o registro da tabela `Usuarios` ou recriar o banco local de desenvolvimento. Em ambiente `Production`, o seed demonstrativo é **bloqueado automaticamente**.

### 1.3 Subir o SQL Server e Aplicar todas as Migrations

```powershell
# 1. Restaurar ferramentas locais (.config/dotnet-tools.json -> dotnet-ef 8.0.34) e pacotes NuGet
dotnet tool restore
dotnet restore EcoTrack.sln

# 2. Subir apenas o container do SQL Server e aguardar healthcheck
docker compose up -d sqlserver --wait

# 3. Carregar variáveis do .env na sessão atual do PowerShell
Get-Content .env | Where-Object { $_ -and $_ -notmatch '^#' } | ForEach-Object {
    $parts = $_ -split '=', 2
    [Environment]::SetEnvironmentVariable($parts[0].Trim(), $parts[1].Trim(), 'Process')
}

# 4. Aplicar todas as 3 migrations no banco EcoTrackDB
$env:ConnectionStrings__DefaultConnection = "Server=127.0.0.1,$($env:SQLSERVER_PORT);Database=$($env:SQLSERVER_DB);User Id=sa;Password=$($env:SQLSERVER_SA_PASSWORD);TrustServerCertificate=True;Encrypt=True;"
dotnet tool run dotnet-ef database update --project src/EcoTrack.API/EcoTrack.API.csproj --startup-project src/EcoTrack.API/EcoTrack.API.csproj
```

### 1.4 Executar a API e Acessar o Swagger

**Opção A — Via Docker Compose (recomendada)**:
```powershell
docker compose up -d --build
```
A aplicação e a API ficarão disponíveis na mesma origem:
- **Aplicação Web (Blazor WASM)**: `http://localhost:5080/`
- **Swagger UI (Development)**: `http://localhost:5080/swagger`
- **Healthcheck**: `http://localhost:5080/health`

**Opção B — Execução local direta com `dotnet run`**:
Com o `.env` já carregado na sessão (passo 3 acima):
```powershell
$env:Jwt__SigningKey = $env:JWT_SIGNING_KEY
$env:Jwt__Issuer = $env:JWT_ISSUER
$env:Jwt__Audience = $env:JWT_AUDIENCE
$env:Jwt__ExpirationMinutes = $env:JWT_EXPIRATION_MINUTES
$env:Jwt__ClockSkewSeconds = $env:JWT_CLOCK_SKEW_SECONDS
$env:SeedData__Enabled = $env:SEED_DATA_ENABLED
$env:SeedData__DemoUsers__AdminPassword = $env:DEMO_ADMIN_PASSWORD
$env:SeedData__DemoUsers__OperadorPassword = $env:DEMO_OPERADOR_PASSWORD
dotnet run --project src/EcoTrack.API/EcoTrack.API.csproj --urls http://127.0.0.1:5080
```

### 1.5 Autenticar no Swagger UI

1. Abra `http://localhost:5080/swagger`.
2. Execute `POST /api/auth/login` com `admin@ecotrack.example.test` (ou `operador@ecotrack.example.test`) e a senha configurada no seu `.env`.
3. Copie o valor de `accessToken`.
4. Clique no botão **Authorize** (topo direito), cole o token e confirme.
5. Teste os endpoints protegidos (`GET /api/pontos-coleta`, `POST /api/residuos`, `PATCH /api/alertas/{id}/resolver`, etc.).

---

## 2. Guia para a Etapa M4 — Testes xUnit e Homologação (Equipe)

### 2.1 Testes Unitários xUnit em Todos os 8 Controllers

Todos os controllers dependem exclusivamente de interfaces (`IServices.cs`), o que permite testes unitários rápidos e isolados com mocks (ex.: `Moq` ou fakes simples como em `StatusControllerTests.cs`).

**Obrigatoriedade**: implementar testes unitários reais em `tests/EcoTrack.Tests/Controllers/` cobrindo **todos os 8 controllers**, com **pelo menos um teste por controller verificando explicitamente HTTP 200 OK**:

| Controller | Arquivo sugerido | Operação com verificação explícita HTTP 200 | Cenários adicionais recomendados |
| :--- | :--- | :--- | :--- |
| `StatusController` | `StatusControllerTests.cs` *(já existe)* | `GetStatus()` -> `OkObjectResult` (`200`) | Preservar e validar `Environment` em `Production` (`Restricted`) |
| `AuthController` | `AuthControllerTests.cs` | `Login(...)` -> `OkObjectResult` (`200`) | Verificar payload `LoginResponseViewModel` (`TokenType == "Bearer"`, `ExpiresIn == 1800`) |
| `PontosColetaController` | `PontosColetaControllerTests.cs` | `Listar(...)` -> `OkObjectResult` (`200`) | Verificar `PagedResultViewModel` e cálculos derivados do ViewModel |
| `TiposResiduoController` *(M3.1)* | `TiposResiduoControllerTests.cs` | `Listar(...)` -> `OkObjectResult` (`200`) | Verificar catálogo paginado e filtros `reciclavel`/`perigoso` |
| `ResiduosController` | `ResiduosControllerTests.cs` | `Listar(...)` -> `OkObjectResult` (`200`) | `Registrar(...)` -> `CreatedResult` (`201`) |
| `ColetasController` | `ColetasControllerTests.cs` | `Listar(...)` -> `OkObjectResult` (`200`) | `Registrar(...)` -> `CreatedResult` (`201`) |
| `AlertasController` | `AlertasControllerTests.cs` | `Listar(...)` e `Resolver(...)` -> `OkObjectResult` (`200`) | Verificar comportamento idempotente (`JaEstavaResolvido = true`) |
| `IndicadoresController` | `IndicadoresControllerTests.cs` | `Obter(...)` -> `OkObjectResult` (`200`) | Verificar `EstoqueAtual` e `MovimentacaoPeriodo` |

Exemplo de asserção explícita em teste unitário de controller:
```csharp
var okResult = Assert.IsType<OkObjectResult>(result.Result);
Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);
```

### 2.2 Testes HTTP de Integração com `WebApplicationFactory<Program>`

> **Regra crítica de verificação HTTP**: **NÃO** utilize `response.EnsureSuccessStatusCode()` como única comprovação de sucesso! Utilize explicitamente **`Assert.Equal(HttpStatusCode.OK, response.StatusCode)`** (ou `HttpStatusCode.Created`, `HttpStatusCode.Unauthorized`, `HttpStatusCode.Forbidden`, `HttpStatusCode.Conflict`, `HttpStatusCode.TooManyRequests`).

A classe `public partial class Program { }` já está declarada ao final de `src/EcoTrack.API/Program.cs` para habilitar `Microsoft.AspNetCore.Mvc.Testing` (`WebApplicationFactory<Program>`).

Para testar endpoints protegidos com JWT em `WebApplicationFactory<Program>`:
1. Instale `Microsoft.AspNetCore.Mvc.Testing` (`8.0.34`, compatível com .NET 8) no projeto `EcoTrack.Tests`.
2. Sobrescreva a configuração na fábrica (`ConfigureAppConfiguration`) com uma chave de teste >= 32 bytes (`Jwt:SigningKey`), `ConnectionStrings:DefaultConnection` apontando para banco isolado de testes (ou `InMemory`/stub de serviços), e `SeedData:Enabled = false`.
3. Gere um JWT válido no helper de teste usando `JwtTokenService` (ou fazendo `POST /api/auth/login` no banco de teste) e adicione o header:
   ```csharp
   client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
   var response = await client.GetAsync("/api/pontos-coleta");
   Assert.Equal(HttpStatusCode.OK, response.StatusCode);
   ```
4. Valide também os cenários de segurança:
   - Sem token -> `Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode)` (`401`).
   - Operador em `PATCH /api/alertas/1/resolver` -> `Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode)` (`403`).
   - Admin em `PATCH /api/alertas/{id}/resolver` (elegível) -> `Assert.Equal(HttpStatusCode.OK, response.StatusCode)` (`200`).

### 2.3 Coleção Postman (`postman/`)

Criar e exportar a coleção Postman (Collection v2.1) e o arquivo de Environment para a pasta `postman/`:

1. **Variáveis de ambiente do Postman** (sem senhas reais versionadas; usar placeholders no environment exportado):
   - `baseUrl` = `http://localhost:5080`
   - `adminEmail` = `admin@ecotrack.example.test`
   - `adminPassword` = `<CONFIGURE_NO_SEU_POSTMAN>`
   - `operadorEmail` = `operador@ecotrack.example.test`
   - `operadorPassword` = `<CONFIGURE_NO_SEU_POSTMAN>`
   - `accessToken` = *(preenchida automaticamente pelo script de login)*
2. **Script na aba *Tests* (ou *Post-response*) de `POST /api/auth/login`**:
   ```javascript
   pm.test("Status HTTP 200 OK", function () {
       pm.response.to.have.status(200);
   });
   const body = pm.response.json();
   pm.expect(body.accessToken).to.be.a("string").and.not.empty;
   pm.expect(body.tokenType).to.eql("Bearer");
   pm.environment.set("accessToken", body.accessToken);
   ```
3. **Autenticação da coleção**: configure *Authorization Type = Bearer Token* com `{{accessToken}}` no nível da coleção (e *No Auth* nas requisições de login, status, healthcheck e teste de 401 sem token).
4. **Endpoints e cenários obrigatórios na coleção**:
   - Públicos: `GET /api/status` (`200`), `GET /health` (`200`), `POST /api/auth/login` Admin (`200`), `POST /api/auth/login` Operador (`200`), Login inválido (`401`).
   - Sem token em endpoint protegido (`401`).
   - Os 8 endpoints ESG com sucesso (`200`/`201`), incluindo paginação e filtros.
   - Cenários de erro de negócio e validação: depósito com 3 casas decimais (`400`), excesso de capacidade (`409`), coleta acima do saldo do tipo (`409`), recurso inexistente (`404`), Operador tentando `PATCH /api/alertas/{id}/resolver` (`403`), Admin resolvendo alerta elegível (`200`) e idempotência (`200`).
   - Rate Limiting no login (opcional em pasta separada para não bloquear a sequência normal, validando `429`).

---

## 3. Guia para a Etapa M5 — Empacotamento e Entrega Acadêmica (Equipe)

A entrega final deverá gerar **dois arquivos ZIP**:

1. **`EcoTrack-DotNet-CodigoFonte.zip`**
2. **`EcoTrack-DotNet-Postman.zip`**

### 3.1 O que INCLUIR em `EcoTrack-DotNet-CodigoFonte.zip`

- `EcoTrack.sln`, `global.json`
- `src/EcoTrack.API/` (código-fonte, `.csproj`, `appsettings.json`, `appsettings.Development.json`, `Migrations/`, `Properties/`)
- `src/EcoTrack.Web/` (código-fonte Blazor WASM, `.csproj`, `Views/`, `ViewModels/`, `Models/`, `Components/`, `Layout/`, `Services/`, `Interfaces/`, `Security/`, `wwwroot/`)
- `tests/EcoTrack.Tests/` (código de testes xUnit e `.csproj`)
- `Dockerfile`, `docker-compose.yml`, `.dockerignore`, `.gitignore`
- `.env.example` (**somente o exemplo com placeholders!**)
- `.config/dotnet-tools.json`
- `README.md` e toda a pasta `docs/`

### 3.2 O que EXCLUIR obrigatoriamente dos arquivos ZIP

- `.env` ou qualquer `.env.*.local`
- Credenciais reais, senhas, chaves JWT ou tokens gravados
- Pastas `bin/`, `obj/`, `out/`, `TestResults/`
- Pastas de IDE e Git: `.git/`, `.vs/`, `.vscode/`
- Arquivos temporários (`*.log`, `*.tmp`, `*.trx`, `*.user`) e volumes Docker

### 3.3 Comando PowerShell Seguro para Gerar o ZIP de Código-Fonte Limpo

```powershell
# Executar na raiz do projeto (Ecotrack-FIAP)
$staging = Join-Path $env:TEMP "EcoTrack-ZipStaging"
if (Test-Path $staging) { Remove-Item $staging -Recurse -Force }
New-Item -ItemType Directory -Path $staging | Out-Null

# Copiar arquivos essenciais
Copy-Item EcoTrack.sln, global.json, Dockerfile, docker-compose.yml, .dockerignore, .gitignore, .env.example, README.md $staging
Copy-Item .config, docs, src, tests $staging -Recurse

# Remover pastas de build e arquivos sensíveis/temporários que possam existir
Get-ChildItem $staging -Recurse -Directory -Include bin,obj,out,TestResults,.vs,.vscode,.git | Remove-Item -Recurse -Force
Get-ChildItem $staging -Recurse -File -Include .env,.env.local,*.log,*.tmp,*.trx,*.user | Remove-Item -Force

# Verificação de segurança antes de zipar (deve retornar vazio!)
Get-ChildItem $staging -Recurse -Filter ".env"

# Gerar EcoTrack-DotNet-CodigoFonte.zip
Compress-Archive -Path "$staging\*" -DestinationPath "EcoTrack-DotNet-CodigoFonte.zip" -Force
Remove-Item $staging -Recurse -Force

# Gerar EcoTrack-DotNet-Postman.zip (após concluir a M4)
Compress-Archive -Path "postman\*.json" -DestinationPath "EcoTrack-DotNet-Postman.zip" -Force
```

---

## 4. Checklist Final de Entrega Acadêmica (Enunciado FIAP)

- [ ] Projeto compila em .NET 8 com `0 erros` e `0 avisos` (`dotnet build EcoTrack.sln`).
- [ ] Todos os 8 controllers possuem testes unitários xUnit com verificação explícita de **HTTP 200 OK** (sem depender apenas de `EnsureSuccessStatusCode`).
- [ ] `dotnet test EcoTrack.sln` executa com **100% dos testes aprovados**.
- [ ] `docker compose up -d --build` sobe SQL Server 2022 + API na porta `5080` a partir de ambiente limpo após `dotnet-ef database update`.
- [ ] Swagger acessível em `http://localhost:5080/swagger` com botão **Authorize** funcional.
- [ ] Autenticação JWT (`POST /api/auth/login`) e autorização RBAC (`401`/`403`/`200`) funcionando.
- [ ] Todos os 8 endpoints ESG testados e documentados na coleção Postman.
- [ ] `EcoTrack-DotNet-CodigoFonte.zip` verificado: **sem `.env`, sem `bin/`, sem `obj/`, sem segredos**.
- [ ] `EcoTrack-DotNet-Postman.zip` contém a coleção e o environment sem senhas reais.
- [ ] Toda a equipe revisou `docs/SEGURANCA.md`, `docs/ARQUITETURA.md` e `docs/REGRAS-DE-NEGOCIO.md` para a apresentação/defesa.
