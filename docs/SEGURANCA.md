# Segurança da Aplicação — EcoTrack .NET 8 (M3 / M3.1)

Este documento descreve de forma técnica e didática a arquitetura de segurança implementada na etapa **M3 — Segurança, Estabilidade e Transferência à Equipe** e estendida na etapa **M3.1 — Front-end Blazor WebAssembly Mesma Origem**, cobrindo autenticação JWT Bearer, sessão em memória no cliente, armazenamento seguro de senhas, autorização RBAC, rate limiting, tratamento global de exceções, validação de entradas, proteção de segredos e limitações conhecidas do escopo acadêmico.

---

## 1. Conceitos Fundamentais (Guia Didático para Defesa Técnica)

### 1.1 Autenticação vs. Autorização

| Dimensão | Autenticação (*AuthN*) | Autorização (*AuthZ*) |
| :--- | :--- | :--- |
| **Pergunta respondida** | *"Quem é você?"* | *"O que você pode fazer?"* |
| **Mecanismo no EcoTrack** | `POST /api/auth/login` + validação criptográfica de token JWT Bearer (`HS256`) | RBAC (*Role-Based Access Control*) com políticas `OperacaoEsg` e `SomenteAdmin` + `FallbackPolicy` |
| **Código HTTP em falha** | **`401 Unauthorized`** (não autenticado) | **`403 Forbidden`** (autenticado, porém sem permissão) |
| **Exemplo prático** | Chamar `GET /api/pontos-coleta` sem header `Authorization` ou com token expirado/adulterado | Usuário `Operador` autenticado tentar chamar `PATCH /api/alertas/1/resolver` (exclusivo `Admin`) |

### 1.2 Diferença entre HTTP 401 e HTTP 403

- **HTTP `401 Unauthorized`**: o cliente **não provou sua identidade** de forma válida (token ausente, assinatura inválida, token adulterado, `alg: none`, token expirado, `issuer`/`audience` inválidos ou credenciais incorretas no login).
- **HTTP `403 Forbidden`**: o cliente **foi autenticado com sucesso** (o token JWT é válido e confiável), mas o perfil contido na claim `role` não atende à política exigida pelo endpoint.

### 1.3 Como Funciona o JWT (*JSON Web Token*)

Um JWT assinado (`JWS`) possui três partes separadas por ponto (`header.payload.signature`) codificadas em Base64URL:

1. **Header**: identifica o algoritmo criptográfico (`"alg": "HS256"`, `"typ": "JWT"`).
2. **Payload (Claims)**: declarações mínimas e **não sensíveis** sobre o usuário e o token:
   - `sub`: identificador único do usuário (`Usuario.Id`).
   - `email`: e-mail cadastrado do usuário.
   - `name`: nome de exibição.
   - `role`: perfil de acesso extraído exclusivamente do banco (`Admin` ou `Operador`).
   - `jti`: identificador único do token (`GUID`) para rastreabilidade em logs.
   - `iat`, `nbf`, `exp`: datas de emissão, início de validade e expiração (30 minutos).
   - `iss` (`EcoTrack.API`) e `aud` (`EcoTrack.Client`): emissor e audiência esperados.
3. **Signature**: `HMAC-SHA256(base64url(header) + "." + base64url(payload), Jwt:SigningKey)`.

> **Atenção**: o payload do JWT é **codificado em Base64URL, não criptografado**. Por isso, **nunca** são armazenados senhas, hashes, segredos ou dados pessoais sensíveis no payload. A assinatura garante integridade e autenticidade: qualquer alteração em um único bit do header ou payload invalida a assinatura e gera HTTP `401`.

---

## 2. Configuração JWT Bearer Implementada

- **Pacote oficial**: `Microsoft.AspNetCore.Authentication.JwtBearer` `8.0.34` (alinhado ao ASP.NET Core 8.0.34).
- **Algoritmo**: `HS256` (`ValidAlgorithms = [SecurityAlgorithms.HmacSha256]`). Tokens sem assinatura (`alg: none`) ou com outro algoritmo são rejeitados.
- **Chave simétrica**: configurada exclusivamente por variável de ambiente (`Jwt__SigningKey` / `JWT_SIGNING_KEY` no `.env`), com mínimo obrigatório de **256 bits (32 bytes)** e validação *fail-fast* na inicialização (`JwtOptionsValidator` + `.ValidateOnStart()`). A API **não inicia** se a chave estiver ausente, curta ou contiver placeholder.
- **Validações estritas**:
  - `ValidateIssuerSigningKey = true`
  - `RequireSignedTokens = true`
  - `RequireExpirationTime = true`
  - `ValidateIssuer = true` (`EcoTrack.API`)
  - `ValidateAudience = true` (`EcoTrack.Client`)
  - `ValidateLifetime = true`
  - `ExpirationMinutes = 30` (`expiresIn = 1800` segundos)
  - `ClockSkew = TimeSpan.FromSeconds(30)` (reduzido e explicitamente configurado; padrão do framework seria 5 minutos)
  - `MapInboundClaims = false`, `NameClaimType = "name"`, `RoleClaimType = "role"`
  - `RequireHttpsMetadata = !env.IsDevelopment()`

### Limitação Documentada — Revogação Imediata de Tokens

Por ser uma autenticação JWT *stateless* dentro do escopo acadêmico atual (sem refresh token nem *denylist* distribuída em Redis), **não existe revogação imediata (antes dos 30 minutos de expiração)** de um token já emitido. Em um cenário real de produção, recomenda-se reduzir o tempo de vida do access token, adotar *refresh tokens* rotativos com revogação em banco/cache e/ou lista de revogação indexada por `jti`.

---

## 3. Armazenamento Seguro de Senhas

- **Mecanismo oficial**: `PasswordHasher<Usuario>` (`Microsoft.Extensions.Identity.Core` `8.0.34`), configurado explicitamente em `PasswordHasherCompatibilityMode.IdentityV3` com **`210.000` iterações PBKDF2-HMAC-SHA512**, sal criptográfico aleatório de 128 bits e subchave de 256 bits.
- **Proibições cumpridas**: nenhuma senha é armazenada em texto puro, nem com algoritmos inadequados (MD5 ou SHA-256 simples).
- **Rehash automático**: se `VerifyHashedPassword` retornar `PasswordVerificationResult.SuccessRehashNeeded`, o `AuthService` regenera o hash com os parâmetros atuais e persiste no banco automaticamente.
- **Normalização de e-mail**: `EmailNormalizer.Normalize` aplica `Trim().ToUpperInvariant()` em `Usuario.EmailNormalizado`, protegido por índice único `IX_Usuarios_EmailNormalizado` (independente da *collation* do banco).
- **Prevenção de enumeração de contas**: usuário inexistente, usuário inativo (`Ativo = false`) e senha incorreta retornam exatamente **HTTP `401`** com a mesma mensagem genérica `"Credenciais inválidas."`, além de verificação simulada de hash para mitigar diferença de tempo de resposta.

---

## 4. Usuários Demonstrativos (Exclusivo Development)

Os dois usuários demonstrativos pertencem exclusivamente ao domínio reservado `example.test` (RFC 2606):

| E-mail | Perfil (`PerfilAcesso`) | Variável de ambiente da senha |
| :--- | :--- | :--- |
| `admin@ecotrack.example.test` | `Admin` | `DEMO_ADMIN_PASSWORD` (`SeedData__DemoUsers__AdminPassword`) |
| `operador@ecotrack.example.test` | `Operador` | `DEMO_OPERADOR_PASSWORD` (`SeedData__DemoUsers__OperadorPassword`) |

- O seed (`SeedData.InitializeDemoUsersAsync`) é **idempotente** (verifica `EmailNormalizado` antes de inserir).
- **Bloqueio em Production**: o seed verifica `environment.IsDevelopment()` tanto em `Program.cs` quanto internamente em `SeedData.InitializeDemoUsersAsync`, impedindo a criação automática de usuários demo fora de `Development`.
- **Sem segredos no código ou Git**: senhas não existem no código-fonte nem no `.env.example`; se a variável estiver ausente ou contiver placeholder, o usuário demonstrativo não é criado.

---

## 5. Matriz de Autorização (RBAC)

A política padrão (`FallbackPolicy`) exige usuário autenticado em toda a API, com exceções públicas explicitamente marcadas com `[AllowAnonymous]` ou `.AllowAnonymous()`. O perfil do usuário provém **exclusivamente** do banco de dados no momento do login e é assinado no JWT; o cliente nunca pode enviar ou alterar sua própria role (inclusive bloqueado por `JsonUnmappedMemberHandling.Disallow`).

| Endpoint | Público | `Operador` | `Admin` | Observação |
| :--- | :---: | :---: | :---: | :--- |
| `POST /api/auth/login` | Sim | Sim | Sim | `[AllowAnonymous]` + Rate Limiting |
| `GET /api/status` | Sim | Sim | Sim | `[AllowAnonymous]`, sem dados sensíveis internos |
| `GET /health`, `/health/live`, `/health/ready` | Sim | Sim | Sim | `.AllowAnonymous()`, sem vazamento de `Exception.Message` |
| `GET /api/pontos-coleta` | 401 | **200** | **200** | Política `OperacaoEsg` |
| `GET /api/tipos-residuo` *(M3.1)* | 401 | **200** | **200** | Política `OperacaoEsg` (catálogo paginado) |
| `GET /api/residuos` | 401 | **200** | **200** | Política `OperacaoEsg` |
| `POST /api/residuos` | 401 | **201** | **201** | Política `OperacaoEsg` (registra `userId` e `role` em log) |
| `GET /api/coletas` | 401 | **200** | **200** | Política `OperacaoEsg` (registra `userId` e `role` em log) |
| `POST /api/coletas` | 401 | **201** | **201** | Política `OperacaoEsg` |
| `GET /api/alertas` | 401 | **200** | **200** | Política `OperacaoEsg` |
| `GET /api/indicadores` | 401 | **200** | **200** | Política `OperacaoEsg` |
| `PATCH /api/alertas/{id}/resolver` | 401 | **403** | **200** | Política `SomenteAdmin` (registra `userId` e `role` em log) |

Qualquer outro perfil (ex.: `Auditor`) recebe **HTTP `403 Forbidden`** em todos os endpoints ESG protegidos.

---

## 6. Rate Limiting no Login

- **Mecanismo**: `Microsoft.AspNetCore.RateLimiting` nativo do ASP.NET Core 8 (`FixedWindowRateLimiter`), política `LoginRateLimit` aplicada ao `POST /api/auth/login`.
- **Configuração padrão** (ajustável via variáveis de ambiente):
  - `RateLimiting:Login:PermitLimit = 5` (`RATE_LIMIT_LOGIN_PERMIT_LIMIT`)
  - `RateLimiting:Login:WindowSeconds = 60` (`RATE_LIMIT_LOGIN_WINDOW_SECONDS`)
  - `RateLimiting:Login:QueueLimit = 0`
- **Chave de partição**: `HttpContext.Connection.RemoteIpAddress`. A API **não confia** em cabeçalhos `X-Forwarded-For` arbitrários enviados pelo cliente, impedindo burla trivial por spoofing de header.
- **Resposta quando excedido**: **HTTP `429 Too Many Requests`** com `ProblemDetails` RFC 7807, cabeçalho `Retry-After` e log estruturado da tentativa bloqueada (sem registrar credenciais).
- **Limitação documentada**: o rate limiter em memória atende adequadamente ao cenário acadêmico de instância única, mas **não substitui** um limitador distribuído (ex.: Redis / API Gateway / WAF) em arquiteturas com múltiplas réplicas em produção.

---

## 7. Tratamento Global de Exceções, Validação e Segurança HTTP

### 7.1 `GlobalExceptionHandler` (`IExceptionHandler`) e `ProblemDetails`

Todas as respostas de erro seguem **RFC 7807 (`application/problem+json`)** com `type`, `title`, `status`, `detail`, `instance` e `traceId`:

| Situação | HTTP Status | Origem |
| :--- | :---: | :--- |
| Falha de validação (`ModelState`, JSON inválido, overposting, `BusinessValidationException`) | `400` | `InvalidModelStateResponseFactory` / `GlobalExceptionHandler` |
| Não autenticado (sem token, token inválido/expirado, credenciais inválidas) | `401` | `JwtBearerEvents.OnChallenge` / `UnauthorizedDomainException` |
| Acesso negado (perfil insuficiente) | `403` | `JwtBearerEvents.OnForbidden` / `ForbiddenDomainException` |
| Recurso inexistente (`NotFoundException`) | `404` | `GlobalExceptionHandler` |
| Regra de negócio ou concorrência (`ConflictException`, `DbUpdateConcurrencyException`) | `409` | `GlobalExceptionHandler` |
| Excesso de requisições no login | `429` | `RateLimiterOptions.OnRejected` |
| Erro inesperado não tratado | `500` | `GlobalExceptionHandler` (detalhes técnicos apenas nos logs internos) |

Nunca são expostos ao cliente: *stack traces*, *connection strings*, segredos, tokens, senhas, mensagens internas de SQL Server ou caminhos do sistema operacional.

### 7.2 Revisão de Validação e Proteção contra Overposting

- **`UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow`**: rejeita propriedades não declaradas nos ViewModels com HTTP `400` (proteção contra *overposting*).
- **Precisão decimal `decimal(12,2)` e cultura `pt-BR`**: atributos `[DecimalRangeInvariant]` e `[MaxDecimalPlaces(2)]` validam limites sem depender da cultura do sistema operacional e rejeitam explicitamente valores com mais de 2 casas decimais com HTTP `400`.
- **Proteção contra overflow em `Skip`**: `PaginationQueryViewModel` limita `Page` em `1..100000` e `PageSize` em `1..100`, usando aritmética segura em `long` no cálculo de `Skip`.
- **Enums e datas**: `[EnumDataType]` rejeita valores numéricos fora do enum; datas fora de `1970..2100` ou com `DataInicioUtc > DataFimUtc` retornam HTTP `400`.
- **SQL parametrizado**: 100% das consultas utilizam LINQ/EF Core parametrizado, sem concatenação de entradas em SQL.
- **Alertas históricos (`DepositoResiduoId = null`)**: preservam o valor `null` sem fabricação de vínculos históricos e validam o saldo consolidado de resíduos perigosos no ponto antes de permitir resolução.

### 7.3 Ordem do Pipeline, Cabeçalhos HTTP, CORS e HTTPS

Ordem configurada em `Program.cs`:
1. `UseExceptionHandler()`
2. `UseMiddleware<RequestCorrelationMiddleware>()` — propaga/gera `X-Correlation-Id` (sincronizado com `traceId`) e injeta `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer`, `X-Permitted-Cross-Domain-Policies: none`, `Permissions-Policy` e `Cache-Control: no-store` em `/api/*`.
3. `UseSwagger()` / `UseSwaggerUI()` — **habilitado exclusivamente em `Development`**.
4. `UseBlazorFrameworkFiles()` + `UseDefaultFiles()` + `UseStaticFiles()` — serve exclusivamente o shell público da SPA e ativos estáticos locais na mesma origem (`http://localhost:5080/`).
5. `UseRouting()`
6. `UseRateLimiter()`
7. `UseAuthentication()`
8. `UseAuthorization()`
9. `MapControllers()` e `MapHealthChecks()`
10. `MapFallbackToFile` restrito por expressão regular (`^(?!api(?:/|$)|swagger(?:/|$)|health(?:/|$)|_framework(?:/|$)).*`) — impede que o fallback SPA intercepte rotas de API, Swagger ou Healthcheck ou converta erros HTTP da API em HTML.

- **CORS**: propositalmente não habilitado de forma permissiva (sem `AllowAnyOrigin` nem credenciais cross-origin). Como o front-end Blazor WebAssembly e a API são servidos na **mesma origem (`http://localhost:5080`)**, não há necessidade de relaxar CORS.
- **Segurança da Sessão no Front-end (`EcoTrack.Web/Security/`)**:
  - O JWT é mantido **exclusivamente em memória** (`InMemorySessionStore`), sem persistência em `localStorage`, `sessionStorage` ou cookies.
  - Senhas e chaves JWT nunca são armazenadas no navegador nem embutidas no código do cliente.
  - `JwtAuthorizationMessageHandler` anexa `Authorization: Bearer` apenas a requisições para a **mesma origem** (`NavigationManager.BaseUri`) e nunca para `/api/auth/login` ou origens externas.
  - Expiração do token ou resposta `HTTP 401` limpa a sessão em memória e redireciona para `/login`; `HTTP 403` preserva a sessão e exibe aviso de perfil insuficiente.
  - O controle visual por perfil (ocultação do botão de resolução de alertas para `Operador`) é estritamente complementar: a autorização real permanece garantida pela API (`[Authorize(Policy = EcoTrackPolicies.SomenteAdmin)]`).
- **HTTP vs. HTTPS**: a execução em `http://localhost:5080` destina-se **exclusivamente à demonstração acadêmica local**. HTTPS/TLS **não** está configurado no container local; qualquer implantação remota ou produtiva exige terminação TLS/HTTPS obrigatória (reverse proxy/ingress com certificado válido + HSTS + `RequireHttpsMetadata = true`).

---

## 8. Como Autenticar e Testar no Swagger UI

1. Acesse `http://localhost:5080/swagger` (disponível em ambiente `Development`).
2. Expanda **`POST /api/auth/login`**, clique em **Try it out** e informe o e-mail demonstrativo (`admin@ecotrack.example.test` ou `operador@ecotrack.example.test`) e a senha configurada no seu arquivo `.env` local.
3. Clique em **Execute** e copie o valor do campo **`accessToken`** da resposta HTTP `200`.
4. Clique no botão **Authorize** (cadeado no topo direito do Swagger UI).
5. Cole apenas o token copiado no campo **Value** (o Swagger aplica automaticamente o prefixo `Bearer `) e clique em **Authorize** > **Close**.
6. Execute qualquer endpoint protegido (`GET /api/pontos-coleta`, `POST /api/residuos`, `GET /api/indicadores`, etc.):
   - Com token **Admin**: todos os 8 endpoints ESG funcionam, incluindo `PATCH /api/alertas/{id}/resolver`.
   - Com token **Operador**: os 7 endpoints operacionais funcionam e `PATCH /api/alertas/{id}/resolver` retorna **HTTP `403 Forbidden`**.

---

## 9. Logs, Rastreabilidade e Limitações de Produção

- Logs estruturados em UTC com `traceId` registram: login bem-sucedido/falho (com motivo e `usuarioId` quando aplicável), rehash de senha, bloqueios `401`/`403`/`429`, conflitos de concorrência (`409`), erros inesperados (`500`) e autoria (`userId` + `role`) das operações críticas (`POST /api/residuos`, `POST /api/coletas`, `PATCH /api/alertas/{id}/resolver`).
- `EnableSensitiveDataLogging` **não** é habilitado. Senhas, hashes, tokens JWT completos, cabeçalhos `Authorization` e *connection strings* nunca são registrados.
- **Declaração de escopo**: este projeto **não está pronto para produção**; trata-se de entrega acadêmica segura dentro do escopo FIAP, pendente de HTTPS/TLS real, revogação distribuída de tokens, rate limiting distribuído, observabilidade externa e cobertura completa de testes automatizados (M4).
