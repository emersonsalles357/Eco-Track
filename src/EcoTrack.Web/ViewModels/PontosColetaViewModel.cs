using EcoTrack.Web.Interfaces;
using EcoTrack.Web.Models;

namespace EcoTrack.Web.ViewModels;

public sealed class PontosColetaViewModel : ViewModelBase
{
    private readonly IPontoColetaApiService _api;

    public PagedResultModel<PontoColetaModel> Result { get; private set; } = new();
    public string? NomeFiltro { get; set; }
    public string? StatusFiltro { get; set; }
    public string? OcupacaoFiltro { get; set; }
    public int Page { get; private set; } = 1;
    public int PageSize { get; private set; } = 10;
    public bool IsTableView { get; private set; }

    public PontosColetaViewModel(IPontoColetaApiService api)
    {
        _api = api;
    }

    public void SetViewMode(bool tableView)
    {
        IsTableView = tableView;
        NotifyStateChanged();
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
            decimal? minOcupacao = OcupacaoFiltro switch
            {
                "atencao" => 80m,
                "lotado" => 100m,
                "50" => 50m,
                _ => null
            };

            var filtro = new PontoColetaFiltroModel
            {
                Page = Page,
                PageSize = PageSize,
                Nome = NomeFiltro,
                Status = string.IsNullOrWhiteSpace(StatusFiltro) ? null : StatusFiltro,
                PercentualMinimoOcupacao = minOcupacao
            };

            var response = await _api.ListarAsync(filtro);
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
        NomeFiltro = null;
        StatusFiltro = null;
        OcupacaoFiltro = null;
        return LoadAsync(1);
    }

    public Task ChangePageSizeAsync(int newPageSize)
    {
        PageSize = newPageSize;
        return LoadAsync(1);
    }
}
