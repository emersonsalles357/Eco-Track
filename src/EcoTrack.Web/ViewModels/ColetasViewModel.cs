using EcoTrack.Web.Interfaces;
using EcoTrack.Web.Models;

namespace EcoTrack.Web.ViewModels;

public sealed class ColetasViewModel : ViewModelBase
{
    private readonly IColetaApiService _coletaApi;
    private readonly IPontoColetaApiService _pontoApi;
    private readonly ITipoResiduoApiService _tipoApi;
    private readonly IIndicadoresApiService _indicadoresApi;
    private readonly IToastService _toast;

    public PagedResultModel<ColetaResiduoModel> Result { get; private set; } = new();
    public List<PontoColetaModel> PontosColeta { get; private set; } = new();
    public List<TipoResiduoModel> TiposResiduo { get; private set; } = new();

    // Filtros
    public int? FiltroPontoColetaId { get; set; }
    public int? FiltroTipoResiduoId { get; set; }
    public DateTime? FiltroDataInicioLocal { get; set; }
    public DateTime? FiltroDataFimLocal { get; set; }
    public string? FiltroDestinacaoFinal { get; set; }
    public int Page { get; private set; } = 1;
    public int PageSize { get; private set; } = 10;

    // Modal de nova coleta
    public bool IsModalOpen { get; private set; }
    public RegistrarColetaModel Form { get; private set; } = new();
    public bool IsLoadingStock { get; private set; }
    public List<EstoquePorTipoResiduoModel> EstoqueDoPontoSelecionado { get; private set; } = new();
    public string? FormErrorTitle { get; private set; }
    public string? FormErrorMessage { get; private set; }
    public IReadOnlyList<string> FormValidationErrors { get; private set; } = Array.Empty<string>();

    // Resultado recente
    public ColetaRegistradaModel? UltimaColetaRegistrada { get; private set; }

    public PontoColetaModel? PontoSelecionado => PontosColeta.FirstOrDefault(p => p.Id == Form.PontoColetaId);
    public EstoquePorTipoResiduoModel? SaldoTipoSelecionado =>
        EstoqueDoPontoSelecionado.FirstOrDefault(e => e.TipoResiduoId == Form.TipoResiduoId);

    public ColetasViewModel(
        IColetaApiService coletaApi,
        IPontoColetaApiService pontoApi,
        ITipoResiduoApiService tipoApi,
        IIndicadoresApiService indicadoresApi,
        IToastService toast)
    {
        _coletaApi = coletaApi;
        _pontoApi = pontoApi;
        _tipoApi = tipoApi;
        _indicadoresApi = indicadoresApi;
        _toast = toast;
    }

    public async Task InitializeAsync()
    {
        await Task.WhenAll(LoadCatalogsAsync(), LoadAsync(1));
    }

    public async Task LoadCatalogsAsync()
    {
        var pontosTask = _pontoApi.ListarAsync(new PontoColetaFiltroModel { Page = 1, PageSize = 100 });
        var tiposTask = _tipoApi.ListarAsync(new TipoResiduoFiltroModel { Page = 1, PageSize = 100 });
        await Task.WhenAll(pontosTask, tiposTask);

        var pontosRes = await pontosTask;
        if (pontosRes.IsSuccess && pontosRes.Data is not null)
        {
            PontosColeta = pontosRes.Data.Items;
        }

        var tiposRes = await tiposTask;
        if (tiposRes.IsSuccess && tiposRes.Data is not null)
        {
            TiposResiduo = tiposRes.Data.Items;
        }

        NotifyStateChanged();
    }

    public async Task LoadAsync(int? targetPage = null)
    {
        if (targetPage.HasValue)
        {
            Page = Math.Max(1, targetPage.Value);
        }

        if (FiltroDataInicioLocal.HasValue && FiltroDataFimLocal.HasValue && FiltroDataInicioLocal > FiltroDataFimLocal)
        {
            ErrorTitle = "Período inválido";
            ErrorMessage = "A data inicial não pode ser posterior à data final.";
            NotifyStateChanged();
            return;
        }

        IsLoading = true;
        ClearError();
        NotifyStateChanged();

        try
        {
            var filtro = new ColetaFiltroModel
            {
                Page = Page,
                PageSize = PageSize,
                PontoColetaId = FiltroPontoColetaId,
                TipoResiduoId = FiltroTipoResiduoId,
                DataInicioUtc = FiltroDataInicioLocal.HasValue
                    ? DateTime.SpecifyKind(FiltroDataInicioLocal.Value.Date, DateTimeKind.Local).ToUniversalTime()
                    : null,
                DataFimUtc = FiltroDataFimLocal.HasValue
                    ? DateTime.SpecifyKind(FiltroDataFimLocal.Value.Date.AddDays(1).AddTicks(-1), DateTimeKind.Local).ToUniversalTime()
                    : null,
                DestinacaoFinal = FiltroDestinacaoFinal
            };

            var response = await _coletaApi.ListarAsync(filtro);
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
        FiltroTipoResiduoId = null;
        FiltroDataInicioLocal = null;
        FiltroDataFimLocal = null;
        FiltroDestinacaoFinal = null;
        return LoadAsync(1);
    }

    public Task ChangePageSizeAsync(int newSize)
    {
        PageSize = newSize;
        return LoadAsync(1);
    }

    public void OpenNewCollectionModal()
    {
        Form = new RegistrarColetaModel();
        EstoqueDoPontoSelecionado = new();
        ClearFormError();
        IsModalOpen = true;
        NotifyStateChanged();
    }

    public void CloseModal()
    {
        if (IsSubmitting) return;
        IsModalOpen = false;
        ClearFormError();
        NotifyStateChanged();
    }

    public void DismissLastResultBanner()
    {
        UltimaColetaRegistrada = null;
        NotifyStateChanged();
    }

    public async Task OnFormPointChangedAsync(int pontoColetaId)
    {
        Form.PontoColetaId = pontoColetaId;
        EstoqueDoPontoSelecionado = new();
        ClearFormError();

        if (pontoColetaId <= 0)
        {
            NotifyStateChanged();
            return;
        }

        IsLoadingStock = true;
        NotifyStateChanged();

        try
        {
            var res = await _indicadoresApi.ObterAsync(new IndicadoresFiltroModel { PontoColetaId = pontoColetaId });
            if (res.IsSuccess && res.Data is not null)
            {
                EstoqueDoPontoSelecionado = res.Data.EstoqueAtual.QuantidadeArmazenadaPorTipoResiduo;
            }
        }
        finally
        {
            IsLoadingStock = false;
            NotifyStateChanged();
        }
    }

    public async Task SubmitCollectionAsync()
    {
        if (IsSubmitting) return;

        ClearFormError();
        IsSubmitting = true;
        NotifyStateChanged();

        try
        {
            var response = await _coletaApi.RegistrarAsync(Form);
            if (response.IsSuccess && response.Data is not null)
            {
                UltimaColetaRegistrada = response.Data;
                IsModalOpen = false;

                var autoResolved = response.Data.AlertasResolvidosAutomaticamente.Count;
                var extra = autoResolved > 0
                    ? $" {autoResolved} alerta(s) de capacidade resolvido(s) automaticamente."
                    : string.Empty;

                _toast.ShowSuccess(
                    "Coleta registrada",
                    $"Coleta #{response.Data.Id} salva com sucesso.{extra}");

                await Task.WhenAll(LoadCatalogsAsync(), LoadAsync(1));
                return;
            }

            FormErrorTitle = response.IsConflict
                ? "Saldo insuficiente ou conflito de concorrência"
                : (response.ErrorTitle ?? "Não foi possível registrar a coleta");
            FormErrorMessage = response.ErrorMessage ?? "Verifique os dados informados e o saldo disponível.";
            FormValidationErrors = response.ValidationErrors;
        }
        finally
        {
            IsSubmitting = false;
            NotifyStateChanged();
        }
    }

    private void ClearFormError()
    {
        FormErrorTitle = null;
        FormErrorMessage = null;
        FormValidationErrors = Array.Empty<string>();
    }
}
