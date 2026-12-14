using EcoTrack.Web.Interfaces;
using EcoTrack.Web.Models;

namespace EcoTrack.Web.ViewModels;

public sealed class DashboardViewModel : ViewModelBase
{
    private readonly IIndicadoresApiService _indicadoresApi;
    private readonly IPontoColetaApiService _pontoColetaApi;
    private readonly IAlertaApiService _alertaApi;

    public IndicadoresEsgModel? Indicadores { get; private set; }
    public List<PontoColetaModel> PontosColeta { get; private set; } = new();
    public List<AlertaAmbientalModel> AlertasAtivos { get; private set; } = new();

    public int? SelectedPontoColetaId { get; set; }
    public DateTime? DataInicioLocal { get; set; }
    public DateTime? DataFimLocal { get; set; }

    public int ChartRevision { get; private set; }

    public int CountCritica => AlertasAtivos.Count(a => a.NivelSeveridade.Equals("Critica", StringComparison.OrdinalIgnoreCase));
    public int CountAlta => AlertasAtivos.Count(a => a.NivelSeveridade.Equals("Alta", StringComparison.OrdinalIgnoreCase));
    public int CountMedia => AlertasAtivos.Count(a => a.NivelSeveridade.Equals("Media", StringComparison.OrdinalIgnoreCase));
    public int CountBaixa => AlertasAtivos.Count(a => a.NivelSeveridade.Equals("Baixa", StringComparison.OrdinalIgnoreCase));

    public decimal CapacidadeDisponivelGlobalKg => Indicadores is null
        ? 0m
        : Math.Max(0m, Indicadores.EstoqueAtual.CapacidadeTotalPontosAtivosKg - Indicadores.EstoqueAtual.QuantidadeAtualmenteArmazenadaKg);

    public bool HasPeriodFilter => DataInicioLocal.HasValue || DataFimLocal.HasValue;

    public DashboardViewModel(
        IIndicadoresApiService indicadoresApi,
        IPontoColetaApiService pontoColetaApi,
        IAlertaApiService alertaApi)
    {
        _indicadoresApi = indicadoresApi;
        _pontoColetaApi = pontoColetaApi;
        _alertaApi = alertaApi;
    }

    public async Task InitializeAsync()
    {
        await LoadAllAsync();
    }

    public async Task ApplyFiltersAsync()
    {
        if (DataInicioLocal.HasValue && DataFimLocal.HasValue && DataInicioLocal.Value > DataFimLocal.Value)
        {
            ErrorTitle = "Período inválido";
            ErrorMessage = "A data inicial não pode ser posterior à data final.";
            NotifyStateChanged();
            return;
        }

        await LoadAllAsync();
    }

    public async Task ClearFiltersAsync()
    {
        SelectedPontoColetaId = null;
        DataInicioLocal = null;
        DataFimLocal = null;
        await LoadAllAsync();
    }

    public async Task LoadAllAsync()
    {
        IsLoading = true;
        ClearError();
        NotifyStateChanged();

        try
        {
            var filtroIndicadores = new IndicadoresFiltroModel
            {
                PontoColetaId = SelectedPontoColetaId,
                DataInicioUtc = DataInicioLocal.HasValue
                    ? DateTime.SpecifyKind(DataInicioLocal.Value.Date, DateTimeKind.Local).ToUniversalTime()
                    : null,
                DataFimUtc = DataFimLocal.HasValue
                    ? DateTime.SpecifyKind(DataFimLocal.Value.Date.AddDays(1).AddTicks(-1), DateTimeKind.Local).ToUniversalTime()
                    : null
            };

            var indicadoresTask = _indicadoresApi.ObterAsync(filtroIndicadores);
            var pontosTask = _pontoColetaApi.ListarAsync(new PontoColetaFiltroModel { Page = 1, PageSize = 100 });
            var alertasAbertosTask = _alertaApi.ListarAsync(new AlertaFiltroModel
            {
                Page = 1,
                PageSize = 100,
                PontoColetaId = SelectedPontoColetaId,
                Status = "Aberto"
            });
            var alertasAnaliseTask = _alertaApi.ListarAsync(new AlertaFiltroModel
            {
                Page = 1,
                PageSize = 100,
                PontoColetaId = SelectedPontoColetaId,
                Status = "EmAnalise"
            });

            await Task.WhenAll(indicadoresTask, pontosTask, alertasAbertosTask, alertasAnaliseTask);

            var indRes = await indicadoresTask;
            if (!indRes.IsSuccess || indRes.Data is null)
            {
                ApplyError(indRes);
                return;
            }

            Indicadores = indRes.Data;

            var pontosRes = await pontosTask;
            if (pontosRes.IsSuccess && pontosRes.Data is not null)
            {
                PontosColeta = pontosRes.Data.Items;
            }

            var ativos = new List<AlertaAmbientalModel>();
            var abertosRes = await alertasAbertosTask;
            if (abertosRes.IsSuccess && abertosRes.Data is not null)
            {
                ativos.AddRange(abertosRes.Data.Items);
            }

            var analiseRes = await alertasAnaliseTask;
            if (analiseRes.IsSuccess && analiseRes.Data is not null)
            {
                ativos.AddRange(analiseRes.Data.Items);
            }

            AlertasAtivos = ativos;
            ChartRevision++;
        }
        finally
        {
            IsLoading = false;
            NotifyStateChanged();
        }
    }

    public object? BuildResiduosPorTipoChartConfig()
    {
        var items = Indicadores?.EstoqueAtual.QuantidadeArmazenadaPorTipoResiduo
            .Where(x => x.QuantidadeArmazenadaKg > 0)
            .OrderByDescending(x => x.QuantidadeArmazenadaKg)
            .ToList();

        if (items is null || items.Count == 0) return null;

        var palette = new[] { "#064E3B", "#10B981", "#0EA5E9", "#D97706", "#DC2626", "#6366F1", "#14B8A6" };
        return new
        {
            type = "doughnut",
            data = new
            {
                labels = items.Select(x => x.TipoResiduoNome).ToArray(),
                datasets = new[]
                {
                    new
                    {
                        label = "Estoque armazenado",
                        data = items.Select(x => x.QuantidadeArmazenadaKg).ToArray(),
                        backgroundColor = items.Select((_, idx) => palette[idx % palette.Length]).ToArray(),
                        cutout = "62%"
                    }
                }
            }
        };
    }

    public object? BuildCapacidadeChartConfig()
    {
        if (Indicadores is null || Indicadores.EstoqueAtual.CapacidadeTotalPontosAtivosKg <= 0) return null;

        var usado = Indicadores.EstoqueAtual.QuantidadeAtualmenteArmazenadaKg;
        var disponivel = CapacidadeDisponivelGlobalKg;
        var pct = Indicadores.EstoqueAtual.PercentualOcupacaoGlobal;
        var usedColor = pct >= 100m ? "#DC2626" : pct >= 80m ? "#D97706" : "#10B981";

        return new
        {
            type = "doughnut",
            data = new
            {
                labels = new[] { "Armazenado (kg)", "Disponível (kg)" },
                datasets = new[]
                {
                    new
                    {
                        label = "Capacidade",
                        data = new[] { usado, disponivel },
                        backgroundColor = new[] { usedColor, "#CBD5E1" },
                        cutout = "68%"
                    }
                }
            }
        };
    }

    public object? BuildOcupacaoPontosChartConfig()
    {
        var list = SelectedPontoColetaId.HasValue
            ? PontosColeta.Where(p => p.Id == SelectedPontoColetaId.Value).ToList()
            : PontosColeta.OrderByDescending(p => p.PercentualOcupacao).ToList();

        if (list.Count == 0) return null;

        return new
        {
            type = "bar",
            data = new
            {
                labels = list.Select(p => p.Nome.Replace("Ecoponto ", string.Empty)).ToArray(),
                datasets = new[]
                {
                    new
                    {
                        label = "Ocupação (%)",
                        data = list.Select(p => p.PercentualOcupacao).ToArray(),
                        backgroundColor = list.Select(p =>
                            p.PercentualOcupacao >= 100m ? "#DC2626" :
                            p.PercentualOcupacao >= 80m ? "#D97706" : "#10B981").ToArray(),
                        borderRadius = 6,
                        maxBarThickness = 28
                    }
                }
            },
            options = new
            {
                indexAxis = "y",
                plugins = new { legend = new { display = false } },
                scales = new
                {
                    x = new { min = 0, max = 100 }
                }
            }
        };
    }

    public object? BuildMovimentacaoChartConfig()
    {
        if (Indicadores is null) return null;

        var m = Indicadores.MovimentacaoPeriodo;
        if (m.QuantidadeDepositadaKg == 0 && m.QuantidadeColetadaKg == 0 && m.QuantidadeEfetivamenteRecicladaKg == 0)
        {
            return null;
        }

        return new
        {
            type = "bar",
            data = new
            {
                labels = new[] { "Depositado", "Coletado", "Reciclado" },
                datasets = new[]
                {
                    new
                    {
                        label = "Volume (kg)",
                        data = new[] { m.QuantidadeDepositadaKg, m.QuantidadeColetadaKg, m.QuantidadeEfetivamenteRecicladaKg },
                        backgroundColor = new[] { "#064E3B", "#0EA5E9", "#10B981" },
                        borderRadius = 8,
                        maxBarThickness = 56
                    }
                }
            },
            options = new
            {
                plugins = new { legend = new { display = false } }
            }
        };
    }

    public object? BuildSeveridadeAlertasChartConfig()
    {
        if (AlertasAtivos.Count == 0) return null;

        return new
        {
            type = "bar",
            data = new
            {
                labels = new[] { "Crítica", "Alta", "Média", "Baixa" },
                datasets = new[]
                {
                    new
                    {
                        label = "Alertas ativos",
                        data = new[] { CountCritica, CountAlta, CountMedia, CountBaixa },
                        backgroundColor = new[] { "#DC2626", "#D97706", "#0EA5E9", "#10B981" },
                        borderRadius = 8,
                        maxBarThickness = 48
                    }
                }
            },
            options = new
            {
                plugins = new { legend = new { display = false } },
                scales = new
                {
                    y = new { ticks = new { precision = 0 } }
                }
            }
        };
    }
}
