# Design System — EcoTrack UI (M3.1)

Este documento define a identidade visual, os tokens de design, as diretrizes tipográficas, os estados semânticos, a acessibilidade e a biblioteca de componentes reutilizáveis da plataforma web **EcoTrack** (`src/EcoTrack.Web`).

---

## 1. Direção Visual Aplicada

A interface foi concebida segundo cinco pilares de design para plataformas SaaS ambientais:

- **Bolder**: personalidade visual editorial e institucional própria (tela de login em composição assimétrica de duas áreas, sidebar arquitetural em verde esmeralda profundo `#052E24`, identidade geométrica circular-folha original), evitando a aparência de templates administrativos genéricos.
- **Distill**: remoção de ruídos visuais, cartões decorativos sem função, métricas fictícias e botões sem ação. Toda informação visível corresponde diretamente a dados reais da API.
- **Colorize**: paleta coerente com sustentabilidade e tecnologia, atribuindo cores semânticas rigorosas para capacidade normal, atenção (≥ 80%), lotação/criticidade (100% ou resíduo perigoso) e níveis de severidade de alertas.
- **Polish**: tipografia **Inter** variável servida localmente (sem CDN), numerais tabulares (`font-variant-numeric: tabular-nums`), grade de espaçamento de 4 px / 8 px, foco visível de teclado e microinterações suaves com suporte a `prefers-reduced-motion`.
- **Audit**: avaliação real de hierarquia, contraste, responsividade (desktop, tablet e mobile) e usabilidade executada sobre a aplicação em execução. *(Nota: a ferramenta automatizada externa "Impeccable" não está instalada neste ambiente; os princípios foram aplicados e auditados manualmente e via inspeção real de navegador.)*

---

## 2. Identidade Visual e Marca

- **Símbolo original (`EcoLogo.razor` e `wwwroot/favicon.svg`)**: emblema geométrico combinando dois arcos direcionais de economia circular (`#34D399` e `#10B981`) com uma folha estilizada central em `#ECFDF5` sobre base esmeralda profunda `#064E3B`.
- **Logotipo tipográfico**: `EcoTrack` em peso `800` com `letter-spacing: -0.03em` e subtítulo institucional `GESTÃO ESG`.

---

## 3. Tokens de Cores e Validação de Contraste (WCAG 2.2 AA)

Definidos em `src/EcoTrack.Web/wwwroot/css/tokens.css` via **CSS Custom Properties** para tema claro (`[data-theme="light"]`) e tema escuro (`[data-theme="dark"]`):

### 3.1 Paleta Base

| Token | Valor Hex | Função | Contraste Validado |
| :--- | :--- | :--- | :--- |
| `--eco-emerald-900` | `#064E3B` | Cor primária institucional / botões primários (tema claro) | **9.5:1** com `#FFFFFF` (AAA) |
| `--eco-emerald-700` | `#047857` | Texto de destaque verde e badges de sucesso (tema claro) | **5.48:1** em `#FFFFFF` (AA+) |
| `--eco-emerald-500` | `#10B981` | Verde tecnológico para barras, indicadores gráficos, foco e acento escuro | Uso gráfico / tema escuro |
| `--eco-emerald-400` | `#34D399` | Acento e textos de destaque sobre fundo escuro (`#0B1117` / `#052E24`) | **9.8:1** em `#0B1117` (AAA) |
| `--eco-slate-900` | `#0F172A` | Texto primário (tema claro) | **17.4:1** em `#F8FAFC` (AAA) |
| `--eco-slate-600` | `#475569` | Texto secundário (tema claro) | **7.58:1** em `#FFFFFF` (AAA) |
| `--eco-slate-50` | `#F8FAFC` | Canvas principal (tema claro) | Superfície neutra |
| `--eco-white` | `#FFFFFF` | Cartões e superfícies elevadas (tema claro) | Superfície elevada |
| `--eco-amber-600` / `700` | `#D97706` / `#B45309` | Atenção (≥ 80% ocupação, severidade Alta) | `#B45309` em `#FFFBEB`: **5.0:1+** (AA) |
| `--eco-red-600` / `700` | `#DC2626` / `#B91C1C` | Crítico / Lotado / Resíduo perigoso / Erros | `#B91C1C` em `#FEF2F2`: **6.1:1+** (AA+) |

### 3.2 Tema Escuro (`[data-theme="dark"]`)

- Canvas: `#0B1117` | Superfície: `#111A22` | Superfície sutil: `#17222D` | Sidebar: `#081218`
- Texto primário: `#F1F5F9` | Secundário: `#B8C5D6` | Muted: `#94A3B8`
- Bordas: `#223140` (padrão) e `#32465A` (forte)
- Gráficos Chart.js atualizam cores de legendas, grades e tooltips dinamicamente ao alternar o tema.

---

## 4. Tipografia, Espaçamento, Bordas e Elevação

- **Família principal**: `'Inter'` (variável `woff2` empacotada localmente em `wwwroot/fonts/inter-var-latin.woff2` e `inter-var-latin-ext.woff2`, com fallback de sistema `-apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif`).
- **Escala tipográfica**: `--text-xs` (12 px), `--text-sm` (14 px), `--text-base` (15 px), `--text-lg` (18 px), `--text-xl` (22 px), `--text-2xl` (28 px), `--text-3xl` (34 px).
- **Alinhamento numérico**: classe `.tabular` (`font-variant-numeric: tabular-nums`) aplicada em pesos (kg), percentuais (%), datas e contadores.
- **Espaçamento**: escala baseada em 4 px (`--space-1: 4px` até `--space-12: 48px`).
- **Raios de borda**: `--radius-sm` (6 px), `--radius-md` (10 px), `--radius-lg` (14 px), `--radius-xl` (18 px), `--radius-pill` (9999 px).
- **Sombras**: discretas e funcionais (`--shadow-xs` a `--shadow-lg`), evitando elevação excessiva.
- **Transições**: `--transition-fast` (140 ms) e `--transition-base` (200 ms), desabilitadas automaticamente sob `@media (prefers-reduced-motion: reduce)`.
- **Breakpoints responsivos**: `1200 px` (KPIs 4→2 colunas), `1024 px` (sidebar fixa→drawer mobile, login 2→1 coluna, gráficos 2→1 coluna), `768 px` (tabelas desktop→cartões mobile), `480 px` (grade única em smartphones 390 px / 360 px).

---

## 5. Semântica Visual (Cor + Texto + Ícone)

Nenhuma informação crítica depende exclusivamente de cor:

| Domínio | Estado | Variante | Ícone + Texto |
| :--- | :--- | :--- | :--- |
| Ponto de coleta | Normal (< 80%) | `ok` | `check-circle` + "Normal" |
| Ponto de coleta | Atenção (80%–99,99%) | `warn` | `alert-triangle` + "Atenção" |
| Ponto de coleta | Lotado (100%) | `crit` | `alert-octagon` + "Lotado" |
| Alerta ambiental | Crítica | `crit` | Borda lateral `#DC2626` + `alert-octagon` + "Severidade Crítica" |
| Alerta ambiental | Alta | `warn` | Borda lateral `#D97706` + `alert-triangle` + "Severidade Alta" |
| Alerta ambiental | Média | `info` | Borda lateral `#0EA5E9` + `info` + "Severidade Média" |
| Alerta ambiental | Baixa | `ok` | Borda lateral `#10B981` + `check-circle` + "Severidade Baixa" |
| Tipo de resíduo | Reciclável / Perigoso | `ok` / `crit` | `recycle` + "Reciclável" · `alert-triangle` + "Perigoso" |

---

## 6. Componentes Reutilizáveis (`src/EcoTrack.Web/Components/`)

| Componente | Responsabilidade |
| :--- | :--- |
| `EcoLogo.razor` | Logotipo tipográfico e emblema SVG original (modos claro, inverso e compacto). |
| `EcoIcon.razor` | Conjunto local de 28+ ícones SVG estilo Lucide (`stroke-width="1.85"`, `aria-hidden="true"`). |
| `KpiCard.razor` | Cartão executivo de indicador com ícone semântico, valor tabular e metadado contextual. |
| `StatusBadge.razor` | Etiqueta semântica acessível combinando cor, ícone e rótulo textual. |
| `OccupancyBar.razor` | Barra de progresso acessível (`role="progressbar"`, `aria-valuenow`) com limiares ESG (80% / 100%). |
| `PaginationBar.razor` | Paginação server-side real com faixa de itens, seletor de `pageSize` e botões acessíveis. |
| `ChartCard.razor` | Container para gráficos Chart.js locais com unidade de medida, resumo textual para leitores de tela (`sr-only`) e ciclo de vida gerenciado (`IAsyncDisposable`). |
| `SkeletonLoader.razor` | Carregamento skeleton animado para KPIs, gráficos, cards e tabelas. |
| `EmptyState.razor` | Estado vazio orientativo com ação contextual opcional. |
| `ErrorBanner.razor` | Banner padronizado para erros HTTP (`400`, `403`, `404`, `409`, `429`, `5xx`), conflitos e avisos com botão de retentativa. |
| `ConfirmModal.razor` | Diálogo modal acessível (`role="dialog"`, `aria-modal="true"`) com proteção contra duplo clique. |
| `ToastHost.razor` | Pilha global de notificações efêmeras com `aria-live="polite"`. |
