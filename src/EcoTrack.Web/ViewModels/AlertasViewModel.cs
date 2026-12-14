using EcoTrack.Web.Interfaces;
using EcoTrack.Web.Models;

namespace EcoTrack.Web.ViewModels;

public sealed class AlertasViewModel : ViewModelBase
{
    private readonly IAlertaApiService _alertaApi;
    private readonly IPontoColetaApiService _pontoApi;
    private readonly ISessionStore _sessionStore;
    private readonly IToastService _toast;

    public PagedResultModel<AlertaAmbientalModel> Result { get; private set; } = new();
    public List<PontoColetaModel> PontosColeta { get; private set; } = new();

    public string StatusTab { get; private set; } = "Aberto"; // "", "Aberto", "EmAnalise", "Resolvido"
    public int? FiltroPontoColetaId { get; set; }
    public string? FiltroSeveridade { get; set; }
    public string? FiltroTipoAlerta { get; set; }
    public int Page { get; private set; } = 1;
    public int PageSize { get; private set; } = 10;

    public bool IsAdmin => _sessionStore.IsAdmin;

    // Modal de confirmação de resolução
    public AlertaAmbientalModel? AlertaParaResolver { get; private set; }
    public string? ResolveErrorTitle { get; private set; }
    public string? ResolveErrorMessage { get; private set; }

    public AlertasViewModel(
        IAlertaApiService alertaApi,
        IPontoColetaApiService pontoApi,
        ISessionStore sessionStore,
        IToastService toast)
    {
        _alertaApi = alertaApi;
        _pontoApi = pontoApi;
        _sessionStore = sessionStore;
        _toast = toast;
    }

    public async Task InitializeAsync()
    {
        var pontosTask = _pontoApi.ListarAsync(new PontoColetaFiltroModel { Page = 1, PageSize = 100 });
        var alertasTask = LoadAsync(1);
        await Task.WhenAll(pontosTask, alertasTask);

        var pontosRes = await pontosTask;
        if (pontosRes.IsSuccess && pontosRes.Data is not null)
        {
            PontosColeta = pontosRes.Data.Items;
            NotifyStateChanged();
        }
    }

    public Task SetStatusTabAsync(string status)
    {
        StatusTab = status;
        return LoadAsync(1);
    }

    public async Task LoadAsync(int? targetPage = null)
    {
        if (targetPage.HasValue)
        {
            Page = Math.Max(1, targetPage.Value);
        }

        IsLoading = true;
        ClearError();
        NotifyStateChanged();

        try
        {
            var filtro = new AlertaFiltroModel
            {
                Page = Page,
                PageSize = PageSize,
                PontoColetaId = FiltroPontoColetaId,
                Severidade = string.IsNullOrWhiteSpace(FiltroSeveridade) ? null : FiltroSeveridade,
                TipoAlerta = string.IsNullOrWhiteSpace(FiltroTipoAlerta) ? null : FiltroTipoAlerta,
                Status = string.IsNullOrWhiteSpace(StatusTab) ? null : StatusTab
            };

            var response = await _alertaApi.ListarAsync(filtro);
            if (response.IsSuccess && response.Data is not null)
            {
                Result = response.Data;
            }
            else
            {
                ApplyError(response);
            }
        }
        finally
        {
            IsLoading = false;
            NotifyStateChanged();
        }
    }

    public Task ApplyFiltersAsync() => LoadAsync(1);

    public Task ClearFiltersAsync()
    {
        FiltroPontoColetaId = null;
        FiltroSeveridade = null;
        FiltroTipoAlerta = null;
        StatusTab = string.Empty;
        return LoadAsync(1);
    }

    public Task ChangePageSizeAsync(int newSize)
    {
        PageSize = newSize;
        return LoadAsync(1);
    }

    public void RequestResolve(AlertaAmbientalModel alerta)
    {
        if (!IsAdmin || string.Equals(alerta.Status, "Resolvido", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        AlertaParaResolver = alerta;
        ResolveErrorTitle = null;
        ResolveErrorMessage = null;
        NotifyStateChanged();
    }

    public void CancelResolve()
    {
        if (IsSubmitting) return;
        AlertaParaResolver = null;
        ResolveErrorTitle = null;
        ResolveErrorMessage = null;
        NotifyStateChanged();
    }

    public async Task ConfirmResolveAsync()
    {
        if (AlertaParaResolver is null || IsSubmitting) return;

        IsSubmitting = true;
        ResolveErrorTitle = null;
        ResolveErrorMessage = null;
        NotifyStateChanged();

        try
        {
            var response = await _alertaApi.ResolverAsync(AlertaParaResolver.Id);
            if (response.IsSuccess && response.Data is not null)
            {
                var info = response.Data;
                AlertaParaResolver = null;

                if (info.JaEstavaResolvido)
                {
                    _toast.ShowInfo("Alerta já resolvido", info.MensagemOperacao);
                }
                else
                {
                    _toast.ShowSuccess("Alerta resolvido", info.MensagemOperacao);
                }

                await LoadAsync(Page);
                return;
            }

            if (response.IsForbidden)
            {
                ResolveErrorTitle = "Permissão insuficiente (HTTP 403)";
                ResolveErrorMessage = response.ErrorMessage ?? "Somente administradores podem resolver alertas manualmente.";
            }
            else if (response.IsNotFound)
            {
                ResolveErrorTitle = "Alerta não encontrado (HTTP 404)";
                ResolveErrorMessage = response.ErrorMessage ?? "O alerta selecionado não foi encontrado na base.";
            }
            else if (response.IsConflict)
            {
                ResolveErrorTitle = "Condição ambiental pendente (HTTP 409)";
                ResolveErrorMessage = response.ErrorMessage ?? "A condição que gerou este alerta ainda não foi normalizada.";
            }
            else
            {
                ResolveErrorTitle = response.ErrorTitle ?? "Erro ao resolver alerta";
                ResolveErrorMessage = response.ErrorMessage ?? "Não foi possível resolver o alerta no momento.";
            }
        }
        finally
        {
            IsSubmitting = false;
            NotifyStateChanged();
        }
    }
}
