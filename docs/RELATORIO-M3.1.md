# Relatório Técnico — Etapa M3.1: Front-end Premium, UI/UX e Experiência do Usuário

**Projeto**: EcoTrack-DotNet8 (Tema ESG: Gestão de Resíduos e Reciclagem — FIAP)  
**Branch**: `feature/m3-1-frontend-uiux` (derivada do baseline M3 `74043a7` na branch `master`, preservado integralmente)  
**Escopo**: Construção do front-end web em **Blazor WebAssembly (.NET 8)** com arquitetura **MVVM**, design system próprio (claro/escuro), integração real mesma-origem com `EcoTrack.API`, Docker atualizado e auditoria visual/responsiva.

> **Declaração de escopo**: esta entrega não inicia as etapas M4 ou M5, não declara o sistema pronto para produção e mantém o **G12 (Homologação visual e funcional pelo proprietário)** explicitamente como **PENDENTE** até validação expressa.

---

## 1. Resumo Executivo

- Criado o projeto independente `src/EcoTrack.Web` (**Blazor WebAssembly .NET 8**, pacotes alinhados em `8.0.34`, `0` avisos de vulnerabilidade NuGet) integrado à solução `EcoTrack.sln`.
- Implementado endpoint mínimo complementar `GET /api/tipos-residuo` (autenticado com política `OperacaoEsg`, paginado, documentado em Swagger/OpenAPI) para abastecer seletores com identificadores reais do SQL Server sem hardcode.
- Hospedagem em **mesma origem** via `EcoTrack.API` (`http://localhost:5080/`), preservando integralmente Swagger (`/swagger`), Healthcheck (`/health`), JWT Bearer, RBAC e Rate Limiting, com fallback SPA restrito por regex para nunca interceptar `/api`, `/swagger`, `/health` ou `/_framework`.
- Validados **0 erros e 0 avisos** na compilação (`dotnet build EcoTrack.sln`), **1/1** teste unitário baseline (`dotnet test`), **14/14** cenários E2E/escrita/RBAC/Rate Limit em banco isolado (`EcoTrackDB_VerifyM31`, removido após o teste), e auditoria real em navegador nas **6 resoluções de referência** (`1920×1080`, `1366×768`, `1024×768`, `768×1024`, `390×844`, `360×800`) com **0 erros de console** e **0 falhas de rede**.

---

## 2. Arquitetura do Front-end (MVVM)

Estrutura implementada em `src/EcoTrack.Web/`:

- `Views/`: 7 telas Razor (`LoginView`, `DashboardView`, `PontosColetaView`, `ResiduosView`, `ColetasView`, `AlertasView`, `ApiDocsView`) + `RedirectToLogin`.
- `ViewModels/`: `ViewModelBase` e 7 ViewModels dedicados gerenciando estado, filtros, paginação, validações, proteção contra duplo envio e coordenação assíncrona.
- `Models/`: contratos tipados espelhando exatamente os ViewModels JSON da `EcoTrack.API`.
- `Components/`: 12 componentes reutilizáveis (`EcoLogo`, `EcoIcon`, `KpiCard`, `StatusBadge`, `OccupancyBar`, `PaginationBar`, `ChartCard`, `SkeletonLoader`, `EmptyState`, `ErrorBanner`, `ConfirmModal`, `ToastHost`).
- `Layout/`: `MainLayout` (sidebar recolhível + drawer mobile + topbar + breadcrumbs + badge de alertas + alternância de tema + sair) e `AuthLayout`.
- `Services/` e `Interfaces/`: `ApiHttpClientBase`, 7 serviços HTTP tipados, `ToastService`, `ThemeService`, `ChartJsInteropService` e `FormattingHelper` (`pt-BR`).
- `Security/`: `InMemorySessionStore` (JWT exclusivamente em RAM), `EcoTrackAuthStateProvider` e `JwtAuthorizationMessageHandler`.

A `EcoTrack.API` permanece como fonte única de verdade para todas as regras ambientais ESG, persistência e RBAC.

---

## 3. Tecnologias Utilizadas

- Blazor WebAssembly `.NET 8` (`8.0.34`) e C# 12
- `Microsoft.AspNetCore.Components.Authorization` (`8.0.34`) e `Microsoft.AspNetCore.Components.WebAssembly.Server` (`8.0.34`)
- CSS moderno com CSS Custom Properties (`tokens.css`, `app.css`)
- Chart.js `4.4.7` hospedado localmente (`wwwroot/lib/chartjs/chart.umd.min.js`)
- Tipografia Inter variável hospedada localmente (`wwwroot/fonts/inter-var-latin*.woff2`)
- Iconografia SVG local inspirada em Lucide (`Components/EcoIcon.razor`) e favicon SVG original (`wwwroot/favicon.svg`)
- Docker multi-stage (`mcr.microsoft.com/dotnet/sdk:8.0` -> `mcr.microsoft.com/dotnet/aspnet:8.0`, usuário não-root `uid=1654(app)`)

---

## 4. Direção Visual Aplicada

Os princípios **Bolder**, **Distill**, **Colorize**, **Polish** e **Audit** foram aplicados diretamente no design system (`docs/DESIGN-SYSTEM.md`) e validados em inspeção real de navegador. *(Nota de transparência: o plugin/ferramenta externa "Impeccable" não estava disponível neste ambiente; nenhuma execução de ferramenta inexistente foi declarada.)*

---

## 5. Verificações Técnicas, Regressão e Auditoria Visual

### 5.1 Compilação, Testes e Regressão em Banco Isolado

| Verificação | Resultado | Evidência |
| :--- | :---: | :--- |
| `dotnet build EcoTrack.sln` | **PASS** | `EcoTrack.Web`, `EcoTrack.API` e `EcoTrack.Tests` — `0 erros`, `0 avisos` |
| `dotnet test EcoTrack.sln` | **PASS** | `1/1` aprovado (baseline M1–M3 preservado) |
| Roteamento mesma-origem e proteção SPA | **PASS** | `/`, `/dashboard`, `/_framework/*`, `/lib/chartjs/*`, `/swagger`, `/health` (`200`); `/api/indicadores` e `/api/tipos-residuo` sem token (`401` JSON); `/api/nao-existe` autenticado (`404`, sem fallback HTML) |
| Fluxos E2E em banco isolado (`EcoTrackDB_VerifyM31`) | **PASS** | **14/14** aprovados: Login Admin/Operador (`200`), `POST /api/residuos` (`201` + alerta perigoso, `409` excesso capacidade), `POST /api/coletas` (`201`, `409` saldo insuficiente), `PATCH /api/alertas/{id}/resolver` (`403` Operador, `409` saldo pendente, `200` Admin, `200` idempotente, `404` inexistente), login inválido (`401`) e Rate Limit (`429` + `Retry-After`). Banco isolado removido ao final. |
| Container Docker (`ecotrack-api:m3.1`) | **PASS** | Build Release multi-stage sem erros; execução como `uid=1654(app)` (não-root); ausência de `.env` confirmada dentro do container |
| Integridade do banco demonstrativo (`EcoTrackDB`) | **PASS** | Preservado sem mutações: `6` TiposResiduo, `5` PontosColeta, `9` DepositosResiduo, `5` ColetasResiduo, `4` AlertasAmbientais, `2` Usuarios e `3` migrations aplicadas |

### 5.2 Auditoria Visual e Responsividade em Navegador Real (`http://localhost:5080/`)

- **Console e Rede**: `0` erros no console do navegador e `0` requisições HTTP com falha durante a navegação completa.
- **Autenticação, Sessão e RBAC na UI**:
  - Login Admin redirecionou para `/dashboard`, exibindo os 8 KPIs reais e 5 gráficos Chart.js com separação clara entre **Estoque Atual** e **Movimentação no Período** em tema claro e tema escuro.
  - Recarregamento completo da página (`F5`) e clique em **Sair** invalidaram a sessão em memória e redirecionaram para `/login`, confirmando ausência de JWT em `localStorage`.
  - Login Operador exibiu o badge `Operador`, o banner informativo em `/alertas` e **0** botões `Resolver alerta` no DOM (enquanto a API retorna `403 Forbidden`).
- **Problemas detectados na 1ª rodada e corrigidos na 2ª rodada**:
  1. Overflow horizontal no `/dashboard` em `≤ 768 px` (causado por itens CSS Grid sem `min-width: 0` envolvendo `<canvas>` e `<table>`) -> **Corrigido e revalidado (`hScrollDelta = 0`, `overflowCount = 0`)**.
  2. Separador `/` excedente no breadcrumb mobile (`≤ 560 px`) -> **Corrigido e revalidado**.
  3. Grade de 3 KPIs em `/documentacao-api` deixando célula vazia em 2 colunas -> **Corrigido e revalidado (3 colunas balanceadas)**.
  4. Breakpoint do login editorial ajustado para manter composição em duas colunas em `1024×768` -> **Corrigido e revalidado**.
- **Validação final nas 6 resoluções de referência** (`hScrollDelta = 0` / sem rolagem horizontal indevida):
  - `1920 × 1080` — **PASS**
  - `1366 × 768` — **PASS**
  - `1024 × 768` — **PASS**
  - `768 × 1024` — **PASS** (`mainRight = 753px`, `overflowCount = 0`)
  - `390 × 844` — **PASS** (`mainRight = 375px`, `overflowCount = 0`, drawer mobile funcional)
  - `360 × 800` — **PASS** (`mainRight = 345px`, `overflowCount = 0`)

---

## 6. Quality Gates da M3.1

| Gate | Descrição | Status |
| :--- | :--- | :---: |
| **G01** | Baseline M3 (`74043a7`) preservado em branch isolada `feature/m3-1-frontend-uiux` | **PASS** |
| **G02** | Projeto Blazor WebAssembly `.NET 8` (`EcoTrack.Web`) compilando com 0 erros e 0 avisos | **PASS** |
| **G03** | Arquitetura MVVM efetivamente aplicada à camada visual (`Views`, `ViewModels`, `Models`, `Services`, `Components`) | **PASS** |
| **G04** | Identidade visual própria, logotipo/favicon originais, design system completo e temas claro/escuro | **PASS** |
| **G05** | Tela de login editorial, sessão JWT em memória, tratamento `401`/`429` (`Retry-After`), expiração e logout | **PASS** |
| **G06** | Dashboard executivo integrado à API (`GET /api/indicadores`), 5 gráficos reais e separação Estoque vs. Movimentação | **PASS** |
| **G07** | Pontos de coleta e Gestão de resíduos integrados com catálogos reais (`GET /api/tipos-residuo`), alertas pós-depósito e `409` | **PASS** |
| **G08** | Gestão de coletas (com saldo real por tipo via API) e Central de alertas com confirmação modal e resolução restrita a Admin | **PASS** |
| **G09** | Segurança preservada: JWT em RAM, sem `localStorage`, RBAC real na API (`401`/`403`) e controle visual complementar | **PASS** |
| **G10** | Responsividade validada nas 6 resoluções (sem overflow horizontal), acessibilidade WCAG 2.2 AA e estados completos de UX | **PASS** |
| **G11** | Docker multi-stage não-root, mesma origem, Swagger preservado e 14/14 verificações de regressão em banco isolado | **PASS** |
| **G12** | Homologação visual e funcional expressa pelo proprietário | **PENDENTE** |

---

## 7. Limitações Conhecidas e Pendências

1. **G12 (Homologação do proprietário)**: pendente de inspeção direta e aprovação expressa do proprietário em `http://localhost:5080/`.
2. **Sessão em memória ao recarregar (`F5`)**: por decisão consciente de segurança (sem JWT em `localStorage`), um recarregamento completo da página exige nova autenticação.
3. **Foco inicial do `FocusOnNavigate`**: em recarregamentos diretos sem interação prévia do ponteiro, o `FocusOnNavigate` do Blazor move o foco de acessibilidade para `<h1>`, podendo exibir o anel `:focus-visible` no primeiro carregamento até o próximo clique.
4. **Escopo acadêmico**: não há HTTPS/TLS no container local nem revogação distribuída de tokens; testes unitários completos dos 8 controllers (M4) e geração dos ZIPs (M5) permanecem sob responsabilidade dos demais integrantes.
