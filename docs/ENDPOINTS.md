# Endpoints e Contratos — EcoTrack .NET 8 (M3.1)

Base URL local (demonstração acadêmica): `http://localhost:5080`  
Aplicação Web Blazor WASM (mesma origem): `http://localhost:5080/`  
Swagger UI (exclusivo `Development`): `http://localhost:5080/swagger`

> **Autenticação obrigatória**: todos os 9 endpoints ESG (8 originais da M2/M3 + catálogo `GET /api/tipos-residuo` adicionado na M3.1) exigem cabeçalho `Authorization: Bearer <accessToken>` obtido em `POST /api/auth/login`.  
> Todas as respostas de erro (`400`, `401`, `403`, `404`, `409`, `429`, `500`) retornam `application/problem+json` (RFC 7807) com `type`, `title`, `status`, `detail`, `instance` e `traceId`.

---

## 0. Autenticação e Operação Pública

### `POST /api/auth/login` (Público — Rate Limiting: 5 req/min por IP)

**Exemplo de requisição**:
```json
{
  "email": "admin@ecotrack.example.test",
  "senha": "<SUA_SENHA_CONFIGURADA_NO_ENV>"
}
```

**Exemplo de resposta (`200 OK`)**:
```json
{
  "accessToken": "<JWT_HS256>",
  "tokenType": "Bearer",
  "expiresIn": 1800,
  "expiresAtUtc": "2026-12-07T21:45:00Z",
  "usuario": {
    "id": 1,
    "nome": "Administrador EcoTrack",
    "email": "admin@ecotrack.example.test",
    "perfilAcesso": "Admin"
  }
}
```

Códigos possíveis: `200 OK`, `400 Bad Request` (e-mail/senha inválidos ou propriedades extras), `401 Unauthorized` (`"Credenciais inválidas."` — mensagem genérica para senha incorreta, usuário inexistente ou inativo), `429 Too Many Requests` (com header `Retry-After`).

### `GET /api/status` (Público)
Retorna status mínimo operacional (`application`, `milestone`, `environment` em Development ou `"Restricted"` fora de Development, `serverTimeUtc`, `status`).

### `GET /health`, `GET /health/live`, `GET /health/ready` (Públicos)
Retornam saúde da API e conectividade com o SQL Server sem expor detalhes internos de exceções.

---

## 1. Pontos de Coleta

### `GET /api/pontos-coleta` (`Admin` e `Operador`)
Filtros query: `page` (`1..100000`, padrão `1`), `pageSize` (`1..100`, padrão `10`), `nome` (máx. 150), `status` (`Ativo`, `Inativo`, `Manutencao`, `Lotado`), `percentualMinimoOcupacao` (`0..100`, até 2 casas decimais).

**Exemplo de resposta (`200 OK`)**:
```json
{
  "items": [
    {
      "id": 2,
      "nome": "Ecoponto Pinheiros",
      "endereco": "Rua Teodoro Sampaio, 850 - Pinheiros, São Paulo - SP",
      "capacidadeMaximaKg": 800.00,
      "quantidadeArmazenadaKg": 650.00,
      "status": "Ativo",
      "dataCadastroUtc": "2026-10-23T20:42:35Z",
      "capacidadeDisponivelKg": 150.00,
      "percentualOcupacao": 81.25,
      "situacaoOperacional": "Atenção"
    }
  ],
  "page": 1,
  "pageSize": 10,
  "totalItems": 1,
  "totalPages": 1,
  "hasPreviousPage": false,
  "hasNextPage": false
}
```
Códigos possíveis: `200 OK`, `400 Bad Request`, `401 Unauthorized`, `403 Forbidden`.

---

## 1.1 Catálogo de Tipos de Resíduo *(adicionado na M3.1)*

### `GET /api/tipos-residuo` (`Admin` e `Operador`)
Lista de forma paginada os tipos de resíduo cadastrados no SQL Server para preenchimento dinâmico de seletores no front-end e integrações externas, eliminando IDs fixos em código.

Filtros query: `page` (`1..100000`, padrão `1`), `pageSize` (`1..100`, padrão `10`), `nome` (máx. 100), `categoria` (máx. 80), `reciclavel` (`true`/`false`), `perigoso` (`true`/`false`).

**Exemplo de resposta (`200 OK`)**:
```json
{
  "items": [
    {
      "id": 6,
      "nome": "Eletrônico",
      "categoria": "Especial",
      "reciclavel": true,
      "perigoso": true,
      "orientacaoDescarte": "Entregar em ponto especializado para logística reversa; não descartar em lixo comum."
    }
  ],
  "page": 1,
  "pageSize": 10,
  "totalItems": 1,
  "totalPages": 1,
  "hasPreviousPage": false,
  "hasNextPage": false
}
```
Códigos possíveis: `200 OK`, `400 Bad Request`, `401 Unauthorized`, `403 Forbidden`.

---

## 2. Depósitos de Resíduos

### `GET /api/residuos` (`Admin` e `Operador`)
Filtros query: `page`, `pageSize`, `pontoColetaId`, `tipoResiduoId`, `dataInicioUtc`, `dataFimUtc`, `reciclavel`, `perigoso`.  
Códigos possíveis: `200 OK`, `400 Bad Request`, `401 Unauthorized`, `403 Forbidden`.

### `POST /api/residuos` (`Admin` e `Operador`)
**Exemplo de requisição**:
```json
{
  "pontoColetaId": 1,
  "tipoResiduoId": 1,
  "quantidadeKg": 120.50,
  "observacoes": "Lote comercial de papelão triado"
}
```
Validações: `quantidadeKg` entre `0.01` e `9999999999.99` com no máximo 2 casas decimais; propriedades não mapeadas são rejeitadas com `400`.

**Exemplo de resposta (`201 Created`)**:
```json
{
  "id": 10,
  "deposito": {
    "id": 10,
    "pontoColetaId": 1,
    "pontoColetaNome": "Ecoponto Vila Mariana",
    "tipoResiduoId": 1,
    "tipoResiduoNome": "Papel",
    "categoria": "Seco",
    "reciclavel": true,
    "perigoso": false,
    "quantidadeKg": 120.50,
    "dataHoraDepositoUtc": "2026-12-07T20:59:29Z",
    "observacoes": "Lote comercial de papelão triado"
  },
  "pontoColetaAtualizado": {
    "id": 1,
    "nome": "Ecoponto Vila Mariana",
    "endereco": "Av. Lins de Vasconcelos, 1222 - Vila Mariana, São Paulo - SP",
    "capacidadeMaximaKg": 1000.00,
    "quantidadeArmazenadaKg": 470.50,
    "status": "Ativo",
    "dataCadastroUtc": "2026-10-08T20:42:35Z",
    "capacidadeDisponivelKg": 529.50,
    "percentualOcupacao": 47.05,
    "situacaoOperacional": "Normal"
  },
  "alertasGeradosOuAtualizados": []
}
```
Códigos possíveis: `201 Created`, `400 Bad Request`, `401 Unauthorized`, `403 Forbidden`, `404 Not Found`, `409 Conflict`.

---

## 3. Coletas / Retiradas

### `GET /api/coletas` (`Admin` e `Operador`)
Filtros query: `page`, `pageSize`, `pontoColetaId`, `tipoResiduoId`, `dataInicioUtc`, `dataFimUtc`, `destinacaoFinal`.  
Códigos possíveis: `200 OK`, `400 Bad Request`, `401 Unauthorized`, `403 Forbidden`.

### `POST /api/coletas` (`Admin` e `Operador`)
**Exemplo de requisição**:
```json
{
  "pontoColetaId": 1,
  "tipoResiduoId": 1,
  "quantidadeColetadaKg": 100.00,
  "destinacaoFinal": "Cooperativa ReciclaSP - Triagem",
  "responsavelColeta": "Equipe EcoLog 01",
  "observacoes": "Retirada programada"
}
```
Códigos possíveis: `201 Created`, `400 Bad Request`, `401 Unauthorized`, `403 Forbidden`, `404 Not Found`, `409 Conflict`.

---

## 4. Alertas Ambientais

### `GET /api/alertas` (`Admin` e `Operador`)
Filtros query: `page`, `pageSize`, `pontoColetaId`, `severidade` (`Baixa`, `Media`, `Alta`, `Critica`), `tipoAlerta`, `status` (`Aberto`, `EmAnalise`, `Resolvido`).  
Ordenação: severidade decrescente (`Critica > Alta > Media > Baixa`), `dataCriacaoUtc` decrescente e `id` decrescente.  
Códigos possíveis: `200 OK`, `400 Bad Request`, `401 Unauthorized`, `403 Forbidden`.

### `PATCH /api/alertas/{id}/resolver` (**Exclusivo `Admin`**)
Valida `id >= 1`, perfil `Admin`, condição ambiental e concorrência otimista (`RowVersion`). Operação idempotente.

**Exemplo de resposta (`200 OK`)**:
```json
{
  "alerta": {
    "id": 5,
    "pontoColetaId": 1,
    "pontoColetaNome": "Ecoponto Vila Mariana",
    "depositoResiduoId": 11,
    "tipoAlerta": "ResiduoPerigoso",
    "mensagem": "Depósito de 150,00 kg de resíduo perigoso (Eletrônico)...",
    "nivelSeveridade": "Alta",
    "status": "Resolvido",
    "dataCriacaoUtc": "2026-12-07T20:59:29Z",
    "dataResolucaoUtc": "2026-12-07T20:59:30Z"
  },
  "jaEstavaResolvido": false,
  "mensagemOperacao": "Alerta ambiental resolvido com sucesso."
}
```
Códigos possíveis: `200 OK` (idempotente), `400 Bad Request`, `401 Unauthorized`, `403 Forbidden` (perfil `Operador`), `404 Not Found`, `409 Conflict`.

---

## 5. Indicadores Ambientais ESG

### `GET /api/indicadores` (`Admin` e `Operador`)
Filtros query: `pontoColetaId`, `dataInicioUtc`, `dataFimUtc`.  
Separa `estoqueAtual` e `movimentacaoPeriodo`, tratando divisões por zero.  
Códigos possíveis: `200 OK`, `400 Bad Request`, `401 Unauthorized`, `403 Forbidden`, `404 Not Found`.

---

## 6. Exemplo de Resposta `ProblemDetails` (RFC 7807)

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.4",
  "title": "Acesso negado",
  "status": 403,
  "detail": "O perfil autenticado não possui permissão para executar esta operação.",
  "instance": "/api/alertas/1/resolver",
  "traceId": "0HN7ABCDEF123:00000001"
}
```
