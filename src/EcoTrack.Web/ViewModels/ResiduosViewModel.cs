using EcoTrack.Web.Interfaces;
using EcoTrack.Web.Models;

namespace EcoTrack.Web.ViewModels;

public sealed class ResiduosViewModel : ViewModelBase
{
    private readonly IResiduoApiService _residuoApi;
    private readonly IPontoColetaApiService _pontoApi;
    private readonly ITipoResiduoApiService _tipoApi;
    private readonly IToastService _toast;

    public PagedResultModel<DepositoResiduoModel> Result { get; private set; } = new();
    public List<PontoColetaModel> PontosColeta { get; private set; } = new();
    public List<TipoResiduoModel> TiposResiduo { get; private set; } = new();

    // Filtros
    public int? FiltroPontoColetaId { get; set; }
    public int? FiltroTipoResiduoId { get; set; }
    public DateTime? FiltroDataInicioLocal { get; set; }
    public DateTime? FiltroDataFimLocal { get; set; }
    public string? FiltroClassificacao { get; set; }
    public int Page { get; private set; } = 1;
    public int PageSize { get; private set; } = 10;

    // Modal de novo depósito
    public bool IsModalOpen { get; private set; }
    public RegistrarDepositoModel Form { get; private set; } = new();
    public string? FormErrorTitle { get; private set; }
    public string? FormErrorMessage { get; private set; }
    public IReadOnlyList<string> FormValidationErrors { get; private set; } = Array.Empty<string>();

    // Resultado recente com alertas gerados
    public DepositoRegistradoModel? UltimoDepositoRegistrado { get; private set; }

    public PontoColetaModel? PontoSelecionado => PontosColeta.FirstOrDefault(p => p.Id == Form.PontoColetaId);
    public TipoResiduoModel? TipoSelecionado => TiposResiduo.FirstOrDefault(t => t.Id == Form.TipoResiduoId);

    public ResiduosViewModel(
        IResiduoApiService residuoApi,
        IPontoColetaApiService pontoApi,
        ITipoResiduoApiService tipoApi,
        IToastService toast)
    {
        _residuoApi = residuoApi;
        _pontoApi = pontoApi;
        _tipoApi = tipoApi;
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
            bool? reciclavel = FiltroClassificacao switch
            {
                "reciclavel" => true,
                "nao-reciclavel" => false,
                _ => null
            };
            bool? perigoso = FiltroClassificacao switch
            {
                "perigoso" => true,
                "nao-perigoso" => false,
                _ => null
            };

            var filtro = new DepositoFiltroModel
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
                Reciclavel = reciclavel,
                Perigoso = perigoso
            };

            var response = await _residuoApi.ListarAsync(filtro);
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
        FiltroClassificacao = null;
        return LoadAsync(1);
    }

    public Task ChangePageSizeAsync(int newSize)
    {
        PageSize = newSize;
        return LoadAsync(1);
    }

    public void OpenNewDepositModal()
    {
        Form = new RegistrarDepositoModel();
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
        UltimoDepositoRegistrado = null;
        NotifyStateChanged();
    }

    public async Task SubmitDepositAsync()
    {
        if (IsSubmitting) return;

        ClearFormError();
        IsSubmitting = true;
        NotifyStateChanged();

        try
        {
            var response = await _residuoApi.RegistrarAsync(Form);
            if (response.IsSuccess && response.Data is not null)
            {
                UltimoDepositoRegistrado = response.Data;
                IsModalOpen = false;

                var alertCount = response.Data.AlertasGeradosOuAtualizados.Count;
                if (alertCount > 0)
                {
                    _toast.ShowWarning(
                        "Depósito registrado com alertas ambientais",
                        $"Depósito #{response.Data.Id} salvo. {alertCount} alerta(s) ambiental(is) gerado(s) ou atualizado(s).");
                }
                else
                {
                    _toast.ShowSuccess(
                        "Depósito registrado",
                        $"Depósito #{response.Data.Id} registrado em {response.Data.Deposito.PontoColetaNome}.");
                }

                await Task.WhenAll(LoadCatalogsAsync(), LoadAsync(1));
                return;
            }

            FormErrorTitle = response.IsConflict
                ? "Conflito de capacidade ou status"
                : (response.ErrorTitle ?? "Não foi possível registrar o depósito");
            FormErrorMessage = response.ErrorMessage ?? "Revise os dados enviados e tente novamente.";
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
