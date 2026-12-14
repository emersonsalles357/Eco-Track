# Banco de Dados — EcoTrack .NET 8 (M3)

## 1. Infraestrutura Docker

- **SGBD**: Microsoft SQL Server 2022 Developer (`mcr.microsoft.com/mssql/server:2022-latest`).
- **Container**: `ecotrack-sqlserver` | **Volume**: `ecotrack_sqlserver_data` | **Banco**: `EcoTrackDB`.
- **Porta local**: `127.0.0.1:14333 -> 1433` (restrita ao host local).
- **Credenciais**: configuradas via `.env` (ignorado pelo Git; modelo em `.env.example`).

---

## 2. Histórico de Migrations (Incremental, sem `EnsureCreated`)

O esquema do banco é versionado exclusivamente por **migrations incrementais do EF Core 8** (sem nunca utilizar `EnsureCreated` nem alterar migrations previamente aplicadas):

1. **`20261207204040_InitialCreate`** (M1): criação das 6 tabelas (`PontosColeta`, `TiposResiduo`, `DepositosResiduo`, `ColetasResiduo`, `AlertasAmbientais`, `Usuarios`), 5 FKs (`NO_ACTION`/`Restrict`), 6 `CHECK constraints`, `RowVersion` em `PontosColeta` e 15 índices base.
2. **`20261207205312_AddAlertTraceabilityAndUniqueIndexes`** (M2):
   - Adiciona coluna opcional `DepositoResiduoId` em `AlertasAmbientais` com FK (`DeleteBehavior.Restrict`) para `DepositosResiduo(Id)`, garantindo rastreabilidade de alertas de resíduos perigosos (RN03).
   - Cria o índice único filtrado `UX_AlertasAmbientais_Ponto_Capacidade_Ativo` em `(PontoColetaId) WHERE [Status] <> N'Resolvido' AND [TipoAlerta] IN (N'CapacidadeAlta', N'CapacidadeCritica')`.
   - Cria o índice único filtrado `UX_AlertasAmbientais_DepositoResiduoId` em `(DepositoResiduoId) WHERE [DepositoResiduoId] IS NOT NULL`.
3. **`20261207211756_AddSecurityUserNormalizedEmailAndAlertConcurrency`** (M3):
   - Adiciona `EmailNormalizado` (`nvarchar(200) NOT NULL`) em `Usuarios`, com backfill SQL seguro para eventuais registros existentes e índice único `IX_Usuarios_EmailNormalizado`, garantindo unicidade independente da *collation*.
   - Amplia `Usuarios.SenhaHash` de `nvarchar(255)` para `nvarchar(512)` para acomodar hashes PBKDF2-HMAC-SHA512 / evoluções futuras do `PasswordHasher`.
   - Adiciona `RowVersion` (`rowversion NOT NULL`) em `AlertasAmbientais`, habilitando controle de concorrência otimista na resolução manual e automática de alertas.

> A aplicação integral das 3 migrations foi validada tanto de forma incremental sobre `EcoTrackDB` (preservando 100% dos registros existentes) quanto a partir de um banco completamente vazio (`EcoTrackDB_M3EmptyTest`).

---

## 3. Tabela `Usuarios` e Armazenamento de Senhas

- `Email`: e-mail em minúsculas para exibição (`admin@ecotrack.example.test`, `operador@ecotrack.example.test`).
- `EmailNormalizado`: versão normalizada (`Trim().ToUpperInvariant()`) indexada com restrição `UNIQUE` (`IX_Usuarios_EmailNormalizado`), utilizada na consulta de autenticação.
- `SenhaHash`: armazena exclusivamente o hash produzido por `PasswordHasher<Usuario>` (Identity V3, PBKDF2-HMAC-SHA512, 210.000 iterações, prefixo `AQAAAA...`). **Nenhuma senha em texto puro é persistida.**
- `PerfilAcesso`: armazenado como `nvarchar(30)` (`Admin`, `Operador`, `Auditor`).
- `Ativo`: `bit` obrigatório (`default true`); usuários com `Ativo = 0` são bloqueados com HTTP `401`.

---

## 4. Otimização de Consultas, Paginação e Índices (Guia Didático)

- **Consultas somente leitura**: todos os endpoints `GET` utilizam `AsNoTracking()` (desativa o *change tracker* do EF Core, reduzindo uso de memória e CPU) e projeção direta com `.Select(...)` para ViewModels (evita carregar colunas desnecessárias e previne consultas N+1).
- **Paginação no banco de dados**: executada diretamente no SQL Server com `SELECT COUNT(*)` e `ORDER BY ... OFFSET @p0 ROWS FETCH NEXT @p1 ROWS ONLY`. Nunca traz tabelas inteiras para a memória da API para paginar com LINQ-to-Objects.
- **Proteção contra overflow de `Skip`**: `PaginationQueryViewModel` limita `Page` em `1..100000` e `PageSize` em `1..100`.
- **Agregações no banco**: saldo por tipo de resíduo (`SUM(Depositos) - SUM(Coletas)`) e indicadores ESG (`SUM`, `COUNT`, `GROUP BY`) executam no SQL Server utilizando os índices compostos `IX_DepositosResiduo_Ponto_Tipo_Data` e `IX_ColetasResiduo_Ponto_Tipo_Data`.
- **Consultas parametrizadas**: 100% das queries passam por EF Core/LINQ parametrizado, prevenindo *SQL Injection*.
- **Datas UTC**: `ValueConverter` global no `EcoTrackDbContext` garante `DateTimeKind.Utc` e serialização ISO-8601 com sufixo `Z`.

---

## 5. Concorrência Otimista e Atomicidade

- **`PontoColeta.RowVersion` (`rowversion`)**: protege depósitos e coletas simultâneos contra condições de corrida (*lost update*). Se duas requisições tentam atualizar o mesmo ponto ao mesmo tempo, a segunda recebe `DbUpdateConcurrencyException`, dispara rollback integral e retorna **HTTP `409 Conflict`**.
- **`AlertaAmbiental.RowVersion` (`rowversion`)**: protege atualizações simultâneas na resolução de alertas (`PATCH /api/alertas/{id}/resolver` vs. resolução automática durante coleta).
- **Transações com resiliência**: operações de escrita executam dentro de `Database.CreateExecutionStrategy().ExecuteAsync(...)` com `BeginTransactionAsync(IsolationLevel.ReadCommitted)`, compatível com `EnableRetryOnFailure` e com rollback garantido em qualquer exceção.
