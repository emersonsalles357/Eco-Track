# Relatório Técnico — M3: Segurança, Estabilidade e Transferência à Equipe (EcoTrack .NET 8)

**Data de conclusão**: 2026-12-07  
**Workspace**: `C:\Users\Desktop\Desktop\Ecotrack-FIAP`  
**Commits anteriores**: M1 `4a3a348` | M2 `b68a9c1`  
**Imagem Docker**: `ecotrack-api:m3` (`http://localhost:5080/swagger`)  
**Parecer para transferência à equipe (M4/M5)**: **GO** *(escopo acadêmico FIAP — não pronto para produção)*

---

## 1. Resumo Executivo

A etapa **M3 — Segurança, Estabilidade e Transferência à Equipe** foi implementada e validada integralmente sobre o baseline da M2, encerrando a implementação sob responsabilidade do integrante atual sem invadir o escopo de M4 (suíte xUnit completa e Postman) nem M5 (empacotamento e entrega final).

Foram implementados: autenticação **JWT Bearer (`HS256`)** via `POST /api/auth/login`, armazenamento seguro de senhas com **`PasswordHasher<Usuario>`** (Identity V3, PBKDF2-HMAC-SHA512, 210.000 iterações e rehash automático), **autorização RBAC** com `FallbackPolicy` obrigatória (`Admin` e `Operador`), **Rate Limiting nativo** no login (`5 req/min` por `RemoteIpAddress`), **`GlobalExceptionHandler` (`IExceptionHandler`)** padronizado em RFC 7807 (`ProblemDetails` + `traceId`), cabeçalhos de segurança HTTP, validação reforçada de entradas (incluindo proteção contra *overposting*, overflow de `Skip`, enums inválidos e precisão `decimal(12,2)`), migration incremental `20261207211756_AddSecurityUserNormalizedEmailAndAlertConcurrency`, botão **Authorize** no Swagger UI e documentação completa de segurança e transferência.

Na bateria automatizada em banco isolado (`EcoTrackDB_M3Verify`), **51/51 verificações** obtiveram **PASS**, e o container **`ecotrack-api:m3`** foi validado ao vivo sobre `EcoTrackDB` sem qualquer vazamento de segredos nos logs.

---

## 2. Quality Gates da M3 (12/12 PASS)

| Gate | Critério | Resultado | Evidência Real |
| :---: | :--- | :---: | :--- |
| **G01** | Baseline M2 preservado e compilação sem erros | **PASS** | `dotnet build EcoTrack.sln`: `0 erros`, `0 avisos`; `dotnet test EcoTrack.sln`: `1/1` aprovado (`StatusControllerTests`); `EcoTrackDB` intacto (5 pontos, 6 tipos, 9 depósitos, 5 coletas, 4 alertas). |
| **G02** | Autenticação JWT corretamente implementada | **PASS** | `POST /api/auth/login` retorna HTTP `200` com `accessToken`, `tokenType="Bearer"`, `expiresIn=1800`, `expiresAtUtc` e dados mínimos do usuário; HS256 >= 256 bits; `ClockSkew=30s`; tokens ausentes, adulterados, `alg:none`, expirados, `issuer` ou `audience` inválidos retornam HTTP `401`. |
| **G03** | Hash seguro de senhas e usuários demonstrativos | **PASS** | `PasswordHasher<Usuario>` (IdentityV3, PBKDF2-HMAC-SHA512, 210.000 iterações); `admin@ecotrack.example.test` e `operador@ecotrack.example.test` persistidos apenas com hash `AQAAAA...` (84 chars) em `Development`; bloqueados em `Production` (`Usuarios=0`); rehash automático `10k -> 210k` validado; normalização de e-mail validada. |
| **G04** | Autorização RBAC com matriz de acesso validada | **PASS** | `FallbackPolicy` exige autenticação; públicos (`login`, `status`, `health/*`) retornam `200`; `Admin` e `Operador` acessam os 7 endpoints ESG operacionais; `Operador` em `PATCH /api/alertas/{id}/resolver` retorna `403` sem alterar o banco; `Auditor` recebe `403`; `Admin` resolve alerta elegível (`200`, idempotente). |
| **G05** | Rate limiting e proteção do login | **PASS** | Política `LoginRateLimit` (5 req/janela por `RemoteIpAddress`): requisições 1–5 processadas, 6ª retorna HTTP `429` + `Retry-After` + `ProblemDetails`; spoofing de `X-Forwarded-For` não burla o limite; recuperação após expiração da janela validada (`200`). |
| **G06** | Validação de entradas e revisão de segurança | **PASS** | Todos os 9 testes negativos validados (`400`): ID `0` na rota, 3 casas decimais (`10.123`), quantidade `0`, overflow de `Skip` (`page=99999999`), enum inválido (`status=999`), intervalo invertido, data sentinela `0001-01-01`, texto só com espaços e *overposting* (`UnmappedMemberHandling.Disallow`). Alertas históricos (`DepositoResiduoId = null`) preservados sem inventar vínculo. |
| **G07** | Tratamento global de exceções e `ProblemDetails` | **PASS** | `GlobalExceptionHandler` (`IExceptionHandler`) + `ProblemDetailsResponseHelper` padronizam `400`, `401`, `403`, `404`, `409`, `429` e `500` em RFC 7807 com `type`, `title`, `status`, `detail`, `instance` e `traceId`, sem expor stack trace, SQL ou segredos; `/health` sanitizado. |
| **G08** | Proteção de credenciais, segredos e configurações | **PASS** | Segredos somente em `.env` local (ignorado pelo Git); `.env.example` contém apenas placeholders; validação *fail-fast* (`ValidateOnStart`) encerra a API com código != 0 para chave JWT ausente, curta (<256 bits) ou placeholder; `/app/.env` inexistente na imagem Docker. |
| **G09** | Logs, rastreabilidade e segurança HTTP | **PASS** | Logs estruturados UTC com `traceId`, eventos de auth/401/403/429/concorrência e autoria (`userId`/`role`) em operações críticas; auditoria dos logs do container confirmou `0` vazamentos; cabeçalhos `X-Correlation-Id`, `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer` e `Cache-Control: no-store` validados; Swagger bloqueado em `Production`. |
| **G10** | Regressão funcional, concorrência e integridade do banco | **PASS** | Paginação, filtros, depósitos, capacidade (`409`), coletas, saldo específico (`409`), alertas automáticos 80%/100%/perigoso, resolução idempotente, indicadores ESG (`2500/550/230 kg`), 6 depósitos paralelos na Lapa (`3x 201`, `3x 409`, saldo `500.00`) e divergência contábil `0` em todos os pontos. |
| **G11** | Docker, migrations, Swagger e dependências | **PASS** | Imagem `ecotrack-api:m3` (multi-stage, usuário não-root `uid=1654`) validada em `http://localhost:5080/swagger` com botão *Authorize* Bearer; migration incremental aplicada em `EcoTrackDB` e bootstrap completo validado em banco vazio (`EcoTrackDB_M3EmptyTest`); `EcoTrack.API` com **0 vulnerabilidades** (2 transitivas legadas apenas em `EcoTrack.Tests` documentadas). |
| **G12** | Documentação, versionamento e transferência à equipe | **PASS** | `README.md`, `ARQUITETURA.md`, `BANCO-DE-DADOS.md`, `REGRAS-DE-NEGOCIO.md`, `ENDPOINTS.md`, `CONTINUIDADE-M4-M5.md` atualizados; `SEGURANCA.md` e `RELATORIO-M3.md` criados; commit local limpo sem segredos. |

---

## 3. Análise de Dependências e Vulnerabilidades

Executado `dotnet list EcoTrack.sln package --vulnerable --include-transitive`:

- **`EcoTrack.API`** (`net8.0`, pacotes Microsoft alinhados à versão `8.0.34`): **0 pacotes vulneráveis** (diretos ou transitivos).
- **`EcoTrack.Tests`** (`net8.0`): reportou 2 vulnerabilidades transitivas herdadas do template padrão do projeto de testes (`coverlet.collector 6.0.0` / `Microsoft.NET.Test.Sdk 17.8.0`):
  - `System.Net.Http 4.3.0` (High — `GHSA-7jgj-8wvc-jh57`)
  - `System.Text.RegularExpressions 4.3.0` (High — `GHSA-cmhx-cq75-c4mj`)
  - **Risco residual e recomendação para M4**: estes pacotes existem apenas no grafo transitivo de build/teste de `EcoTrack.Tests` (não entram no runtime nem na imagem Docker da `EcoTrack.API`). Para não atualizar dependências indiscriminadamente na M3, foram preservados e registrados; na M4, a equipe pode atualizar `Microsoft.NET.Test.Sdk` e `coverlet.collector` para versões compatíveis com .NET 8 caso deseje zerar os avisos no projeto de testes.

---

## 4. Limitações e Riscos Residuais (Escopo Acadêmico)

1. **HTTP local sem TLS**: `http://localhost:5080` destina-se apenas à demonstração local; ambientes remotos exigem HTTPS/TLS obrigatório.
2. **Sem revogação imediata de JWT**: tokens válidos expiram em 30 minutos; não há *denylist* distribuída nem *refresh token* (fora do escopo acadêmico).
3. **Rate Limiting em memória**: adequado à instância única local; ambientes com múltiplas réplicas requerem store distribuído (Redis/API Gateway).
4. **Cobertura xUnit completa e Postman**: permanecem sob responsabilidade da equipe na M4, conforme delimitação das etapas.
5. **Status**: **não pronto para produção** — pronto (**GO**) para transferência controlada à equipe para execução de M4 e M5.
