# Regras de Negócio — EcoTrack .NET 8 (M2 + M3)

## 1. Regras ESG Implementadas (RN01 a RN06)

### RN01 — Capacidade de Armazenamento
- Nenhum depósito pode ultrapassar `PontoColeta.CapacidadeMaximaKg`.
- O ponto de coleta deve estar em status `Ativo` para receber depósitos.
- Pesos devem respeitar o intervalo `0.01 kg` a `9.999.999.999,99 kg` com **no máximo 2 casas decimais** (`decimal(12,2)`); valores com mais de 2 casas decimais, zero ou negativos são rejeitados com **HTTP `400 Bad Request`**.
- Caso a capacidade seja excedida ou o ponto não esteja `Ativo`, a operação é rejeitada com **HTTP `409 Conflict`**, preservando integralmente o saldo anterior e sem gravar depósitos ou alertas.

### RN02 — Alerta Automático de Capacidade
- **Ocupação >= 80% e < 100%**: gera alerta `CapacidadeAlta` (`NivelSeveridade = Alta`, `Status = Aberto`) vinculado ao ponto com percentual de ocupação e data UTC. Se já existir alerta ativo de capacidade no ponto, apenas atualiza a mensagem (sem duplicação).
- **Ocupação == 100%**: altera status do ponto para `Lotado` e eleva o alerta ativo para `CapacidadeCritica` (`NivelSeveridade = Critica`), ou cria um novo caso não exista.
- A unicidade de alertas ativos de capacidade por ponto é reforçada no SQL Server pelo índice único filtrado `UX_AlertasAmbientais_Ponto_Capacidade_Ativo`.

### RN03 — Resíduos Perigosos e Alertas Históricos
- Todo depósito de material com `TipoResiduo.Perigoso = true` gera um alerta `ResiduoPerigoso` (`NivelSeveridade = Alta`, `Status = Aberto`) contendo a quantidade, o tipo de material e a `OrientacaoDescarte` oficial.
- A rastreabilidade é mantida pela FK `AlertaAmbiental.DepositoResiduoId` com índice único filtrado `UX_AlertasAmbientais_DepositoResiduoId`.
- **Alertas históricos com `DepositoResiduoId = NULL`** (originados antes da migration incremental da M2): o sistema **não fabrica vínculos históricos artificiais**; mantém `DepositoResiduoId = null` e valida o saldo consolidado de resíduos perigosos do ponto antes de permitir encerramento.

### RN04 — Saldo por Tipo de Resíduo
- O saldo específico é calculado diretamente no SQL Server como:
  $$\text{Saldo}(ponto, tipo) = \sum \text{Depósitos}(ponto, tipo) - \sum \text{Coletas}(ponto, tipo)$$
- Retiradas de material inexistente no ponto ou com quantidade superior ao saldo específico são rejeitadas com **HTTP `409 Conflict`**, mesmo quando o ponto possui saldo total suficiente em outros materiais.
- Campos `DestinacaoFinal` (3–200 caracteres úteis) e `ResponsavelColeta` (3–150 caracteres úteis) rejeitam textos compostos apenas por espaços em branco (**HTTP `400`**).

### RN05 — Critérios de Resolução de Alertas (RBAC + Condição Ambiental + Idempotência)

- **Restrição de perfil (M3)**: `PATCH /api/alertas/{id}/resolver` é **exclusivo do perfil `Admin`**. Usuários com perfil `Operador` recebem **HTTP `403 Forbidden`** sem qualquer alteração no banco de dados.

| Categoria de Alerta | Resolução Automática na Coleta | Critério para `PATCH /api/alertas/{id}/resolver` (Admin) |
| :--- | :--- | :--- |
| `CapacidadeAlta` / `CapacidadeCritica` | **Sim**, quando a coleta reduz a ocupação do ponto para `< 80%` | Exige ocupação atual `< 80%`; caso contrário retorna **HTTP `409 Conflict`** |
| `ResiduoPerigoso` | **Não** (nunca resolvido automaticamente apenas por queda de ocupação total) | Exige saldo zero (`0 kg`) do resíduo perigoso correspondente (ou consolidado perigoso no ponto para alertas históricos sem `DepositoResiduoId`); caso contrário retorna **HTTP `409 Conflict`** |
| Outras categorias | Não | Permitida manualmente quando não resolvido |

- **Idempotência**: chamadas repetidas de `PATCH /api/alertas/{id}/resolver` em alerta já resolvido retornam **HTTP `200 OK`** com `jaEstavaResolvido = true`, preservando o histórico e a `dataResolucaoUtc` original.

### RN06 — Consistência Transacional, Concorrência e Auditoria
- Depósitos, coletas, atualização de `PontoColeta.QuantidadeArmazenadaKg`/`Status` e criação/resolução de alertas ocorrem na mesma transação atômica.
- `PontoColeta.RowVersion` e `AlertaAmbiental.RowVersion` protegem atualizações concorrentes; em conflito, `DbUpdateConcurrencyException` dispara rollback integral e retorna **HTTP `409 Conflict`**.
- Operações críticas (`POST /api/residuos`, `POST /api/coletas` e `PATCH /api/alertas/{id}/resolver`) registram em log estruturado o `userId`, o `role`, os identificadores afetados, o `traceId` e o timestamp UTC.

---

## 2. Regras de Segurança e Acesso (M3)

- **Autenticação obrigatória por padrão (`FallbackPolicy`)**: todos os endpoints ESG exigem JWT Bearer válido (`HTTP 401` se ausente, adulterado, sem assinatura, expirado ou com issuer/audience inválidos).
- **Autorização RBAC**:
  - `Admin` e `Operador`: acesso aos 7 endpoints operacionais ESG (`GET /api/pontos-coleta`, `GET/POST /api/residuos`, `GET/POST /api/coletas`, `GET /api/alertas`, `GET /api/indicadores`).
  - Exclusivo `Admin`: `PATCH /api/alertas/{id}/resolver`.
  - Outros perfis (ex.: `Auditor`): **HTTP `403 Forbidden`**.
- **Proteção de login**: `POST /api/auth/login` possui Rate Limiting (padrão 5 requisições/minuto por IP, retornando **HTTP `429`**) e mensagens genéricas de erro para não revelar se um e-mail existe ou está inativo.

---

## 3. Metodologia de Indicadores ESG (`GET /api/indicadores`)

- **Estoque atual** (`estoqueAtual`): fotografia instantânea dos pontos, capacidade dos pontos ativos (`Ativo` e `Lotado`), quantidade armazenada, ocupação global, alertas ativos/críticos e estoque atual por tipo de resíduo.
- **Movimentação no período** (`movimentacaoPeriodo`): somas de depósitos e coletas filtráveis por `dataInicioUtc` e `dataFimUtc` (intervalo suportado `1970..2100`, com `dataInicioUtc <= dataFimUtc`).
- **Reciclagem efetiva vs. potencialmente reciclável**: apenas coletas cujo material possui `Reciclavel = true` **e** cuja `DestinacaoFinal` indica recuperação/reciclagem (`recicla`, `cooperativa`, `triagem`, `logística reversa`, `vidraria`, `metalúrgica`, `reaproveitamento`, `reuso`), excluindo explicitamente `aterro`, `incinera` e `descarte`, entram em `quantidadeEfetivamenteRecicladaKg`.
- **Divisão por zero**: quando capacidade total ou quantidade coletada no período for `0`, os percentuais retornam `0.00`. Nenhum fator de emissão de carbono sem metodologia comprovada é estimado.
