using EcoTrack.Web.Models;

namespace EcoTrack.Web.Interfaces;

public interface ISessionStore
{
    UserSession? CurrentSession { get; }
    bool IsAuthenticated { get; }
    bool IsAdmin { get; }
    string? PendingSessionNotice { get; }
    event Action? SessionChanged;

    void SetSession(LoginResponseModel response);
    void ClearSession(string? notice = null);
    string? ConsumeSessionNotice();
}

public interface IAuthApiService
{
    Task<ApiResult<LoginResponseModel>> LoginAsync(LoginRequestModel request, CancellationToken cancellationToken = default);
}

public interface IIndicadoresApiService
{
    Task<ApiResult<IndicadoresEsgModel>> ObterAsync(IndicadoresFiltroModel filtro, CancellationToken cancellationToken = default);
    Task<ApiResult<ApiStatusModel>> ObterStatusApiAsync(CancellationToken cancellationToken = default);
}

public interface IPontoColetaApiService
{
    Task<ApiResult<PagedResultModel<PontoColetaModel>>> ListarAsync(PontoColetaFiltroModel filtro, CancellationToken cancellationToken = default);
}

public interface ITipoResiduoApiService
{
    Task<ApiResult<PagedResultModel<TipoResiduoModel>>> ListarAsync(TipoResiduoFiltroModel filtro, CancellationToken cancellationToken = default);
}

public interface IResiduoApiService
{
    Task<ApiResult<PagedResultModel<DepositoResiduoModel>>> ListarAsync(DepositoFiltroModel filtro, CancellationToken cancellationToken = default);
    Task<ApiResult<DepositoRegistradoModel>> RegistrarAsync(RegistrarDepositoModel request, CancellationToken cancellationToken = default);
}

public interface IColetaApiService
{
    Task<ApiResult<PagedResultModel<ColetaResiduoModel>>> ListarAsync(ColetaFiltroModel filtro, CancellationToken cancellationToken = default);
    Task<ApiResult<ColetaRegistradaModel>> RegistrarAsync(RegistrarColetaModel request, CancellationToken cancellationToken = default);
}

public interface IAlertaApiService
{
    Task<ApiResult<PagedResultModel<AlertaAmbientalModel>>> ListarAsync(AlertaFiltroModel filtro, CancellationToken cancellationToken = default);
    Task<ApiResult<ResolverAlertaResultadoModel>> ResolverAsync(int alertaId, CancellationToken cancellationToken = default);
}

public interface IToastService
{
    IReadOnlyList<ToastMessage> Messages { get; }
    event Action? Changed;

    void ShowSuccess(string title, string message);
    void ShowWarning(string title, string message);
    void ShowError(string title, string message);
    void ShowInfo(string title, string message);
    void Dismiss(Guid id);
}

public interface IThemeService
{
    string CurrentTheme { get; }
    bool IsDark { get; }
    event Action? ThemeChanged;

    Task InitializeAsync();
    Task ToggleAsync();
}

public interface IChartJsInteropService
{
    Task RenderChartAsync(string canvasId, object config, string? unit = null);
    Task DestroyChartAsync(string canvasId);
}
