# 🌱 EcoTrack — Sistema de Gestão e Monitoramento de Resíduos

![.NET 8](https://img.shields.io/badge/.NET-8-512BD4)
![C#](https://img.shields.io/badge/C%23-12-239120)
![ASP.NET Core](https://img.shields.io/badge/ASP.NET%20Core-8-512BD4)
![Blazor WebAssembly](https://img.shields.io/badge/Blazor-WebAssembly-512BD4)
![SQL Server 2022](https://img.shields.io/badge/SQL%20Server-2022-A91D22)
![Entity Framework Core](https://img.shields.io/badge/EF%20Core-8-512BD4)
![Docker](https://img.shields.io/badge/Docker-Compose-2496ED)
![Swagger](https://img.shields.io/badge/Swagger-OpenAPI-356B16)
![JWT](https://img.shields.io/badge/JWT-Bearer-343A40)
![xUnit](https://img.shields.io/badge/Testes-xUnit-343A40)

Projeto acadêmico do curso de **Análise e Desenvolvimento de Sistemas da FIAP** sobre sustentabilidade, gestão ambiental e indicadores ESG.

[Veja as capturas da aplicação](#demonstração-visual) · [Execute localmente](#como-executar-localmente)

## Sobre o projeto

Quando depósitos e retiradas são registrados de forma dispersa, fica difícil saber quanto resíduo há em cada ecoponto, identificar risco de lotação e acompanhar a destinação dos materiais. O EcoTrack reúne essas informações em um fluxo operacional com histórico de movimentações, alertas ambientais e indicadores consolidados. A equipe pode acompanhar a capacidade disponível, localizar ocorrências prioritárias e distinguir o estoque atual da movimentação em um período.

## Funcionalidades

| Recurso | Comportamento implementado |
| --- | --- |
| Autenticação | Login por e-mail e senha com emissão de JWT Bearer. O Blazor mantém a sessão em memória. |
| Perfis de acesso | Administrador e Operador podem consultar dados e registrar depósitos e coletas. A resolução manual de alertas é exclusiva do Administrador. |
| Dashboard ESG | Indicadores de estoque, capacidade, ocupação, alertas e movimentação, com filtros por ecoponto e período, conforme o indicador. A taxa de reciclagem considera a destinação registrada. |
| Pontos de coleta | Consulta paginada por nome, status e ocupação mínima, com capacidade e estoque por unidade. |
| Tipos de resíduos | Catálogo paginado para consulta e seleção nas operações, com classificação ambiental, reciclabilidade e periculosidade. |
| Depósitos | Registro por ecoponto, tipo e quantidade. A API verifica se o ponto está ativo e se há capacidade disponível. |
| Coletas | Registro de retiradas com responsável e destinação final. A validação considera o saldo do tipo de resíduo no ecoponto. |
| Alertas | Geração automática por ocupação elevada, lotação ou depósito de material perigoso. Consulta por situação, ecoponto, tipo e severidade. A resolução respeita a condição ambiental e é idempotente. |
| Persistência | Histórico, atualização de estoque e efeitos sobre alertas persistidos no SQL Server. As operações aplicáveis ocorrem na mesma transação e usam controle de concorrência. |

## Tecnologias

| Camada | Tecnologia | Finalidade |
| --- | --- | --- |
| Linguagem | C# 12 e .NET 8 | Compilação da solução com SDK 8.0.428 definido em [global.json](global.json). |
| Front-end | Blazor WebAssembly 8.0.34, Razor e Chart.js | Interface executada no navegador, com ViewModels e gráficos locais. |
| Back-end | ASP.NET Core 8 | API REST, hospedagem do front-end e healthchecks. |
| Banco de dados | SQL Server 2022 Developer | Persistência relacional em volume Docker para desenvolvimento. |
| ORM | Entity Framework Core 8.0.34 | Consultas, mapeamentos, transações e migrations do SQL Server. |
| Identidade | JWT Bearer HS256, RBAC e ASP.NET Core Identity | Validação de tokens, políticas por perfil e hash de senha. |
| API | Swashbuckle.AspNetCore 6.6.2 | Swagger UI e documento OpenAPI em Development. |
| Containerização | Docker e Docker Compose v2 | Publicação em múltiplos estágios e orquestração da API e do banco. |
| Testes | xUnit 2.5.3 e WebApplicationFactory | Testes de controllers e de integração HTTP. |
| Desenvolvimento | Git, CLI do .NET e dotnet-ef 8.0.34 | Versionamento, compilação, testes e gerenciamento de migrations. |

## Arquitetura

O contêiner da API serve os arquivos estáticos do Blazor WebAssembly. O navegador executa o front-end e acessa a API REST pela mesma origem. Na API, os controllers tratam o contrato HTTP, os serviços aplicam as regras de negócio e os repositórios consultam e gravam dados por meio do Entity Framework Core. O Compose inicia o SQL Server e aguarda seu healthcheck antes de iniciar a API.

```mermaid
flowchart LR
    Web["Navegador · Blazor WebAssembly<br/>Views, ViewModels e serviços HTTP"]
    subgraph Compose["Docker Compose"]
        Api["ASP.NET Core 8<br/>Arquivos do Blazor e controllers REST"]
        Services["Serviços de negócio"]
        Data["Repositórios e EF Core"]
        Sql[("SQL Server 2022")]
        Volume[("Volume de dados")]
        Api --> Services --> Data --> Sql
        Sql --- Volume
    end
    Web -->|"HTTP local na mesma origem · JSON e JWT"| Api
    Api -->|"Entrega dos arquivos WebAssembly"| Web
```

### Estrutura do repositório

```text
.
├── EcoTrack.sln
├── global.json
├── .env.example
├── .config/dotnet-tools.json
├── Dockerfile
├── docker-compose.yml
├── src/
│   ├── EcoTrack.API/
│   │   ├── Controllers/
│   │   ├── Services/
│   │   ├── Repositories/
│   │   ├── Data/
│   │   ├── Migrations/
│   │   └── Security/
│   └── EcoTrack.Web/
│       ├── Views/
│       ├── ViewModels/
│       ├── Components/
│       ├── Services/
│       └── wwwroot/
├── tests/EcoTrack.Tests/
└── docs/
    └── screenshots/
```

- **EcoTrack.API** hospeda a SPA e concentra validação, autorização, regras de negócio e persistência.
- **EcoTrack.Web** reúne páginas, componentes, ViewModels e integração HTTP com a API.
- **EcoTrack.Tests** reúne testes de controllers e do pipeline HTTP de autenticação e autorização.
- **docs** contém a documentação técnica e as capturas da versão homologada.

## Segurança da aplicação

- O JWT Bearer valida assinatura HS256, emissor, audiência e validade. A configuração padrão emite tokens válidos por 30 minutos.
- A autorização exige autenticação por padrão. A API responde com `401` quando a autenticação é necessária e `403` quando o perfil autenticado carece da permissão exigida.
- A autenticação usa o `PasswordHasher<Usuario>` do ASP.NET Core Identity em compatibilidade Identity V3, com PBKDF2 e 210 mil iterações. O serviço atualiza hashes que precisam de rehash após autenticação bem-sucedida.
- A API aplica validação de entrada, respostas estruturadas `ProblemDetails` e limite padrão de cinco tentativas de login por minuto por IP. O Blazor guarda o token em memória durante a sessão.
- O Compose publica as portas em loopback. A API acessa o SQL Server pela rede interna do Compose e a string de conexão de desenvolvimento ativa criptografia com confiança no certificado local. As senhas e a chave JWT vêm do `.env` local, excluído do Git. O repositório inclui apenas o [modelo de configuração](.env.example).

O Compose destina-se à execução acadêmica local. A configuração padrão usa HTTP em loopback e o limitador de login opera em memória por instância. [Documentação de segurança](docs/SEGURANCA.md)

## Como executar localmente

### 1. Clonar e configurar

Instale Git e Docker com Compose v2, com suporte a contêineres Linux. Para compilar, testar ou executar `dotnet-ef` no host, instale também o SDK .NET 8 compatível com [global.json](global.json). Os comandos a seguir usam PowerShell.

```powershell
git clone https://github.com/emersonsalles357/Eco-Track.git
Set-Location Eco-Track
Copy-Item .env.example .env
```

Edite `.env` e substitua os valores de `SQLSERVER_SA_PASSWORD`, `JWT_SIGNING_KEY`, `DEMO_ADMIN_PASSWORD` e `DEMO_OPERADOR_PASSWORD`. Gere senhas distintas e exclusivas dessa instalação, usando ao menos 12 caracteres variados. Para o SQL Server, use maiúsculas, minúsculas, dígitos e símbolos. Use valores compatíveis com o formato dotenv e proteja o arquivo local.

Para gerar a chave JWT, execute o trecho abaixo e coloque o resultado apenas no `.env`.

```powershell
$bytes = New-Object byte[] 48
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
try {
    $rng.GetBytes($bytes)
    [Convert]::ToBase64String($bytes)
}
finally {
    $rng.Dispose()
}
```

### 2. Restaurar, compilar e iniciar

A compilação no host é útil para validar a solução e opcional para a execução via Docker. O [Dockerfile](Dockerfile) restaura e publica o front-end e a API no próprio build da imagem.

```powershell
dotnet tool restore
dotnet restore EcoTrack.sln
dotnet build EcoTrack.sln -c Release --no-restore
docker compose config --quiet
docker compose up -d --build
docker compose ps
```

Em `Development`, a API cria o banco `EcoTrackDB`, aplica as três migrations pendentes e executa os seeds quando `SEED_DATA_ENABLED=true`. Com as senhas configuradas, cria `admin@ecotrack.example.test` e `operador@ecotrack.example.test` na primeira inicialização com o volume vazio. Use a senha correspondente do seu próprio `.env`. As portas padrão são `5080` para a aplicação e `14333` para o SQL Server, ambas em loopback.

| Recurso | Endereço padrão |
| --- | --- |
| Interface | [http://127.0.0.1:5080/](http://127.0.0.1:5080/) |
| Swagger UI | [http://127.0.0.1:5080/swagger](http://127.0.0.1:5080/swagger) |
| Saúde geral | [http://127.0.0.1:5080/health](http://127.0.0.1:5080/health) |
| Processo da API | [http://127.0.0.1:5080/health/live](http://127.0.0.1:5080/health/live) |
| Conexão com SQL Server | [http://127.0.0.1:5080/health/ready](http://127.0.0.1:5080/health/ready) |

No Swagger, faça login por `POST /api/auth/login` e use a opção **Authorize** com o token obtido para consultar rotas protegidas. Consulte os contratos e a matriz de acesso antes de testar operações de escrita. [Endpoints e exemplos](docs/ENDPOINTS.md)

Para encerrar a execução e manter o volume de dados, use o comando abaixo.

```powershell
docker compose down
```

O [guia de continuidade](docs/CONTINUIDADE-M4-M5.md) também descreve a aplicação manual das migrations com `dotnet-ef`.

## Testes e qualidade de software

```powershell
dotnet test EcoTrack.sln -c Release --no-build --no-restore
```

Execute o comando após o build Release. Os testes unitários verificam o contrato HTTP dos controllers com dependências simuladas. Os testes de integração sobem o pipeline ASP.NET Core por meio de `WebApplicationFactory`, exercitam JWT e RBAC e usam o provedor EF Core InMemory para isolar o banco.

Na validação de **14/12/2026**, a compilação Release terminou com **zero avisos e zero erros** e a suíte xUnit aprovou **30 de 30 testes**.

Uma instância independente do Compose validou a execução com **SQL Server 2022**. O histórico do EF confirmou as três migrations e o seed criou as duas contas demonstrativas. O roteiro HTTP verificou login dos dois perfis, controle de acesso, leitura de dados, registro e consulta de um depósito e de uma coleta, rejeição de excesso de capacidade ou saldo e resolução idempotente de alerta. A criação dos registros e o retorno do estoque após a coleta foram confirmados pela API.

## Demonstração visual

Capturas da aplicação em execução com dados demonstrativos.

![Tela de login do EcoTrack](docs/screenshots/01-login.jpg)

![Dashboard com indicadores ESG](docs/screenshots/02-dashboard.jpg)

<details>
<summary>Telas operacionais e Swagger</summary>

![Pontos de coleta e ocupação](docs/screenshots/03-pontos-de-coleta.jpg)

![Histórico de depósitos de resíduos](docs/screenshots/04-gestao-de-residuos.jpg)

![Histórico de coletas](docs/screenshots/05-gestao-de-coletas.jpg)

![Central de alertas ambientais](docs/screenshots/06-central-de-alertas.jpg)

![Swagger UI da API EcoTrack](docs/screenshots/07-swagger.jpg)

</details>

## Documentação técnica

- [Arquitetura](docs/ARQUITETURA.md) e [front-end](docs/FRONTEND.md)
- [Design system](docs/DESIGN-SYSTEM.md)
- [Regras de negócio](docs/REGRAS-DE-NEGOCIO.md) e [modelagem do banco de dados](docs/BANCO-DE-DADOS.md)
- [Endpoints e contratos](docs/ENDPOINTS.md) e [controles de segurança](docs/SEGURANCA.md)

## Contexto acadêmico e créditos

Desenvolvido em equipe na **FIAP**, no curso de **Análise e Desenvolvimento de Sistemas**, como aplicação prática dos conhecimentos da formação a um problema de sustentabilidade e gestão ambiental.

O EcoTrack reúne desenvolvimento full stack em C#, APIs REST, persistência relacional, segurança de aplicações, containerização, testes automatizados e documentação técnica. A versão deste repositório foi homologada em ambiente local, no escopo do projeto acadêmico.
