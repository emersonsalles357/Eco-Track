using EcoTrack.Web.Interfaces;
using EcoTrack.Web.Models;

namespace EcoTrack.Web.ViewModels;

public sealed class ApiDocsViewModel : ViewModelBase
{
    private readonly IIndicadoresApiService _api;

    public ApiStatusModel? ApiStatus { get; private set; }

    public IReadOnlyList<ApiEndpointCatalogItem> Endpoints { get; } = new List<ApiEndpointCatalogItem>
    {
        new("POST", "/api/auth/login", "Público (Rate Limit 5 req/min)", "Autentica usuário e emite JWT HS256 válido por 30 minutos.", "200, 400, 401, 429"),
        new("GET", "/api/indicadores", "Admin, Operador", "Retorna indicadores ESG agregados no SQL Server separando estoque atual e movimentação.", "200, 400, 401, 403, 404"),
        new("GET", "/api/pontos-coleta", "Admin, Operador", "Lista pontos de coleta paginados com capacidade, ocupação e situação operacional.", "200, 400, 401, 403"),
        new("GET", "/api/tipos-residuo", "Admin, Operador", "Lista catálogo paginado de tipos de resíduo com classificação ambiental e orientação.", "200, 400, 401, 403"),
        new("GET", "/api/residuos", "Admin, Operador", "Lista histórico paginado de depósitos de resíduos com filtros ambientais e de período.", "200, 400, 401, 403"),
        new("POST", "/api/residuos", "Admin, Operador", "Registra novo depósito de forma atômica, atualiza saldo e dispara alertas automáticos.", "201, 400, 401, 403, 404, 409"),
        new("GET", "/api/coletas", "Admin, Operador", "Lista histórico paginado de coletas/retiradas com filtros por ponto, tipo e destinação.", "200, 400, 401, 403"),
        new("POST", "/api/coletas", "Admin, Operador", "Registra retirada validando saldo total e por tipo, resolvendo alertas de capacidade elegíveis.", "201, 400, 401, 403, 404, 409"),
        new("GET", "/api/alertas", "Admin, Operador", "Lista alertas ambientais paginados ordenados por severidade e data de criação.", "200, 400, 401, 403"),
        new("PATCH", "/api/alertas/{id}/resolver", "Exclusivo Admin", "Resolve alerta ambiental após validar condição ambiental e concorrência otimista (idempotente).", "200, 400, 401, 403, 404, 409"),
        new("GET", "/api/status", "Público", "Retorna status mínimo operacional da API sem exposição de detalhes sensíveis.", "200"),
        new("GET", "/health", "Público", "Verifica disponibilidade da API e conectividade com SQL Server 2022.", "200, 503")
    };

    public ApiDocsViewModel(IIndicadoresApiService api)
    {
        _api = api;
    }

    public async Task LoadAsync()
    {
        IsLoading = true;
        ClearError();
        NotifyStateChanged();

        try
        {
            var res = await _api.ObterStatusApiAsync();
            if (res.IsSuccess && res.Data is not null)
            {
                ApiStatus = res.Data;
            }
            else
            {
                ApplyError(res);
            }
        }
        finally
        {
            IsLoading = false;
            NotifyStateChanged();
        }
    }
}
