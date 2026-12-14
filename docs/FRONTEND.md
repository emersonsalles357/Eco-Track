# Front-end Web Blazor WebAssembly — EcoTrack .NET 8 (M3.1)

Este documento detalha a arquitetura MVVM do projeto `src/EcoTrack.Web`, sua integração mesma-origem com `src/EcoTrack.API`, o gerenciamento seguro de sessão em memória, as telas implementadas e as instruções de execução.

---

## 1. Stack Tecnológica

- **Framework**: Blazor WebAssembly (`.NET 8`, `Microsoft.AspNetCore.Components.WebAssembly` `8.0.34`, `Microsoft.AspNetCore.Components.Authorization` `8.0.34`).
- **Hospedagem**: Mesma origem via `Microsoft.AspNetCore.Components.WebAssembly.Server` `8.0.34` no projeto `EcoTrack.API` (sem CORS permissivo).
- **Estilização**: CSS moderno com Custom Properties (`tokens.css` e `app.css`), sem bibliotecas pesadas de componentes que restrinjam customização.
- **Gráficos**: Chart.js `4.4.7` hospedado **localmente** em `wwwroot/lib/chartjs/chart.umd.min.js`.
- **Tipografia e Iconografia**: Inter Variable Font local (`wwwroot/fonts/`) e ícones SVG locais estilo Lucide (`Components/EcoIcon.razor`), eliminando dependências externas de CDN em tempo de execução.
- **Comunicação HTTP e Serialização**: `HttpClient` com `JwtAuthorizationMessageHandler` e `System.Text.Json`.

---

## 2. Arquitetura MVVM e Relação com o Back-end

O front-end implementa **MVVM (Model-View-ViewModel)** de forma efetiva na camada visual, complementando o MVVM adaptado da API REST:

```text
src/EcoTrack.Web/
├── Views/        -> Componentes Razor roteáveis (@page) focados em apresentação
├── ViewModels/   -> Estado de tela, comandos assíncronos, validações de formulário,
│                    proteção contra duplo envio e coordenação de chamadas HTTP
├── Models/       -> Contratos tipados de requisição/resposta e modelos de UI
├── Components/   -> Biblioteca de componentes reutilizáveis do Design System
├── Layout/       -> MainLayout (sidebar recolhível + topbar + breadcrumbs) e AuthLayout
├── Services/     -> Clientes HTTP tipados (ApiHttpClientBase + serviços por domínio),
│                    ToastService, ThemeService, ChartJsInteropService, FormattingHelper
├── Interfaces/   -> Contratos de inversão de dependência (ISessionStore, I*ApiService, etc.)
├── Security/     -> InMemorySessionStore, EcoTrackAuthStateProvider, JwtAuthorizationMessageHandler
├── wwwroot/      -> index.html, favicon.svg, css/, js/, fonts/, lib/chartjs/
└── Program.cs    -> Composição de DI, cultura pt-BR e pipeline Blazor WASM
```

### Relação Front-end ↔ Back-end

- **Fonte única de verdade**: todas as regras de negócio ESG (limites de capacidade, saldo por tipo de resíduo, disparo/resolução de alertas, cálculo de indicadores e autorização RBAC) permanecem integralmente na `EcoTrack.API` e no SQL Server 2022.
- **Validações no front-end são complementares**: melhoram a experiência do usuário (feedback imediato, formatação pt-BR, prevenção de envios duplicados), mas **não substituem** nem enfraquecem as validações e políticas RBAC do servidor.

---

## 3. Segurança da Sessão e Integração JWT

- **Token JWT exclusivamente em memória (`InMemorySessionStore`)**: o `accessToken`, a expiração (`expiresAtUtc`) e o perfil (`Usuario`) vivem apenas na memória RAM da aba atual.
  - **Não** há persistência de JWT em `localStorage`, `sessionStorage` ou cookies.
  - **Não** há armazenamento de senhas ou chaves no navegador.
  - **Compromisso documentado**: ao recarregar completamente a página (`F5`), o usuário precisa autenticar-se novamente — escolha consciente de segurança e simplicidade acadêmica.
- **Anexação restrita à mesma origem (`JwtAuthorizationMessageHandler`)**: o cabeçalho `Authorization: Bearer <token>` só é enviado para URLs da mesma origem (`NavigationManager.BaseUri`) e nunca para `/api/auth/login` ou origens externas.
- **Tratamento de expiração e distinção 401 vs. 403**:
  - `HTTP 401` em chamadas autenticadas limpa a sessão em memória, registra aviso de sessão expirada e redireciona para `/login`.
  - `HTTP 403` preserva a sessão e exibe mensagem clara de acesso negado por perfil insuficiente.
- **Controle visual por perfil**: usuários `Operador` não visualizam o botão de resolução manual de alertas na Central de Alertas (enquanto a API continua bloqueando `PATCH /api/alertas/{id}/resolver` com `HTTP 403` para qualquer `Operador`).

---

## 4. Telas Implementadas

| Rota | View / ViewModel | Endpoints Consumidos | Destaques |
| :--- | :--- | :--- | :--- |
| `/login` | `LoginView` / `LoginViewModel` | `POST /api/auth/login` | Composição editorial 2 colunas, exibir/ocultar senha, validação, tratamento `401` e contagem regressiva `429` (`Retry-After`), sem credenciais hardcoded. |
| `/` e `/dashboard` | `DashboardView` / `DashboardViewModel` | `GET /api/indicadores`, `GET /api/pontos-coleta`, `GET /api/alertas` | Separação explícita entre **Estoque Atual** e **Movimentação no Período**, 8 KPIs reais, 5 gráficos Chart.js e filtros por ponto e período. |
| `/pontos-coleta` | `PontosColetaView` / `PontosColetaViewModel` | `GET /api/pontos-coleta` | Alternância Cards/Tabela, busca por nome, filtros por status e ocupação, paginação real e barras de ocupação com Normal/Atenção/Lotado. |
| `/residuos` | `ResiduosView` / `ResiduosViewModel` | `GET /api/residuos`, `POST /api/residuos`, `GET /api/pontos-coleta`, `GET /api/tipos-residuo` | Histórico filtrado e paginado, modal com catálogos reais, prévia de capacidade, orientação de descarte, exibição de alertas gerados e tratamento `409`. |
| `/coletas` | `ColetasView` / `ColetasViewModel` | `GET /api/coletas`, `POST /api/coletas`, `GET /api/pontos-coleta`, `GET /api/tipos-residuo`, `GET /api/indicadores` | Histórico paginado, consulta ao vivo do saldo real por tipo de resíduo no ponto selecionado, exibição de alertas resolvidos automaticamente e tratamento `409`. |
| `/alertas` | `AlertasView` / `AlertasViewModel` | `GET /api/alertas`, `PATCH /api/alertas/{id}/resolver`, `GET /api/pontos-coleta` | Abas Abertos / Em análise / Resolvidos / Todos, severidades distintas, resolução exclusiva Admin com confirmação modal e tratamento `403`/`404`/`409`. |
| `/documentacao-api` | `ApiDocsView` / `ApiDocsViewModel` | `GET /api/status` | Catálogo estruturado dos endpoints reais, políticas RBAC e links diretos para `/swagger` e `/health`. |

---

## 5. Hospedagem Mesma Origem e Roteamento SPA

Em `src/EcoTrack.API/Program.cs`:

1. `app.UseBlazorFrameworkFiles()`, `app.UseDefaultFiles()` e `app.UseStaticFiles()` servem apenas o shell público da SPA e ativos estáticos sem expor nenhum dado protegido.
2. O fallback SPA utiliza restrição de rota com *negative lookahead*:
   ```csharp
   app.MapFallbackToFile(
       "{*path:regex(^(?!api(?:/|$)|swagger(?:/|$)|health(?:/|$)|_framework(?:/|$)).*)}",
       "index.html")
       .AllowAnonymous();
   ```
   Isso garante que rotas `/api/*`, `/swagger/*`, `/health/*` e `/_framework/*` **nunca** sejam interceptadas pelo `index.html` nem transformem erros HTTP da API em respostas HTML.

### URLs Oficiais (Docker / Local)

- **Aplicação Web**: `http://localhost:5080/`
- **Swagger UI (Development)**: `http://localhost:5080/swagger`
- **Healthcheck**: `http://localhost:5080/health`

---

## 6. Execução via Docker em Outro Computador

```powershell
# 1. Configurar .env a partir de .env.example (preencher senhas e JWT_SIGNING_KEY)
Copy-Item .env.example .env

# 2. Subir SQL Server e aplicar migrations (na primeira execução)
docker compose up -d sqlserver --wait
# (carregar .env e executar dotnet tool run dotnet-ef database update ...)

# 3. Compilar e subir API + Front-end Blazor WASM na porta 5080
docker compose up -d --build
```

Acesse **`http://localhost:5080/`** no navegador e autentique-se com um usuário cadastrado no SQL Server (em `Development`, `admin@ecotrack.example.test` ou `operador@ecotrack.example.test` com a senha definida no `.env`).
