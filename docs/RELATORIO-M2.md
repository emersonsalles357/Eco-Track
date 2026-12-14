# Relatório Técnico — M2: API RESTful e Regras de Negócio (EcoTrack .NET 8)

**Data de conclusão**: 2026-12-07  
**Workspace**: `C:\Users\Desktop\Desktop\Ecotrack-FIAP`  
**Commit base (M1)**: `4a3a348`  
**Decisão para M3**: **GO**

---

## 1. Resumo Executivo

A etapa **M2 — API RESTful e Regras de Negócio** foi implementada e validada integralmente sobre a fundação da M1. Todos os **8 endpoints ESG obrigatórios** distribuídos em 5 controllers foram entregues respeitando a arquitetura MVVM adaptada, sem lógica de negócio nos controllers e sem exposição direta de entidades persistidas. As regras de negócio **RN01 a RN06**, a paginação e agregações diretamente no SQL Server, a rastreabilidade de alertas de resíduos perigosos, a idempotência da resolução de alertas e o controle de concorrência otimista (`RowVersion` + índices únicos filtrados) foram verificados em **SQL Server 2022 real** em banco isolado (`EcoTrackDB_M2Verify`), preservando intactos os dados demonstrativos de `EcoTrackDB`. A imagem Docker `ecotrack-api:m2` foi reconstruída e validada em execução integrada na porta `5080`.

---

## 2. Quality Gates da M2

| Gate | Critério | Resultado | Evidência Real |
| :---: | :--- | :---: | :--- |
| **G01** | Preservação da M1 e compilação sem erros | **PASS** | `dotnet build EcoTrack.sln`: 0 avisos, 0 erros; `dotnet test EcoTrack.sln`: 1/1 teste M1 aprovado; `EcoTrackDB` intacto (5 pontos, 6 tipos, 9 depósitos, 5 coletas, 4 alertas). |
| **G02** | Arquitetura MVVM e separação de responsabilidades | **PASS** | Controllers finos sem lógica de negócio; ViewModels com lógica de apresentação/estado (`PagedResultViewModel`, `PaginationQueryViewModel`, `PontoColetaViewModel`); `Interfaces/`, `Services/` e `Repositories/` desacoplados via DI. |
| **G03** | Oito endpoints de negócio implementados | **PASS** | Confirmados no OpenAPI `/swagger/v1/swagger.json`: `GET /api/pontos-coleta`, `GET/POST /api/residuos`, `GET/POST /api/coletas`, `GET /api/alertas`, `PATCH /api/alertas/{id}/resolver`, `GET /api/indicadores`. |
| **G04** | Endpoints GET respondendo HTTP 200 | **PASS** | Todos os 5 endpoints GET (+ `/api/status` e `/health`) retornaram HTTP 200 tanto no banco de verificação quanto no container `ecotrack-api:m2` (`http://localhost:5080`). |
| **G05** | Paginação e filtros funcionando | **PASS** | `page=1&pageSize=2` retornou `items=2`, `totalItems=5`, `totalPages=3`, `hasPreviousPage=false`, `hasNextPage=true`; `page=0&pageSize=101` retornou HTTP 400; filtros `percentualMinimoOcupacao=80`, `perigoso=true`, `destinacaoFinal=Cooperativa` e `status=Aberto` validados. |
| **G06** | Depósitos e controle de capacidade (RN01) | **PASS** | Depósito acima da capacidade retornou HTTP 409 sem persistência; depósitos válidos retornaram HTTP 201 com saldo e situação operacional atualizados. |
| **G07** | Coletas e controle de saldo por tipo (RN04) | **PASS** | Coleta de material sem saldo específico no ponto retornou HTTP 409 mesmo havendo 1000 kg de outros materiais; coleta válida retornou HTTP 201 com `saldoRestanteTipoResiduoKg`. |
| **G08** | Alertas ambientais automáticos (RN02/RN03/RN05) | **PASS** | 85% gerou `CapacidadeAlta`; 100% elevou o mesmo alerta para `CapacidadeCritica` sem duplicar; depósito eletrônico gerou `ResiduoPerigoso` vinculado a `DepositoResiduoId`; coleta abaixo de 80% resolveu alerta de capacidade mantendo `ResiduoPerigoso` ativo; `PATCH /resolver` validou condição ambiental e idempotência com `DataResolucaoUtc` preservada. |
| **G09** | Indicadores ESG calculados corretamente | **PASS** | `GET /api/indicadores` separou `estoqueAtual` e `movimentacaoPeriodo`, calculando `2500.00 kg` depositados, `550.00 kg` coletados e `230.00 kg` efetivamente reciclados (excluindo `320.00 kg` orgânicos), tratando divisões por zero. |
| **G10** | Consistência transacional e concorrência (RN06) | **PASS** | 6 depósitos paralelos de `100 kg` na Lapa (`300 kg` disponíveis) resultaram em exatamente `3x HTTP 201` e `3x HTTP 409`, saldo final `500.00 / 500.00 kg` e diferença `0.00` entre estoque e histórico em todos os 5 pontos. |
| **G11** | SQL Server, migrations e otimização de consultas | **PASS** | Migration incremental `20261207205312_AddAlertTraceabilityAndUniqueIndexes` aplicada sem alterar `InitialCreate`; logs EF Core confirmaram `SELECT COUNT(*)` e `OFFSET @__p_0 ROWS FETCH NEXT @__p_1 ROWS ONLY` executados no SQL Server. |
| **G12** | Swagger, documentação, Docker e versionamento | **PASS** | Swagger acessível em `http://localhost:5080/swagger` com XML docs; 7 documentos atualizados/criados; imagem `ecotrack-api:m2` validada; commit local criado sem `.env` ou artefatos de build. |

---

## 3. Pendências para a M3

- Autenticação JWT Bearer (`POST /api/auth/login`) e seed de usuários com hash seguro de senha.
- Proteção por `[Authorize]` e políticas por perfil nos endpoints críticos (`POST` e `PATCH`).
- Consolidação do middleware global em `Middlewares/` e botão *Authorize* no Swagger UI.
- A API permanece restrita a `127.0.0.1:5080` e rede interna Docker até a conclusão da M3 (não pronta para produção).
