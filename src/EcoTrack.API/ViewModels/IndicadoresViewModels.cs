using System.ComponentModel.DataAnnotations;

namespace EcoTrack.API.ViewModels;

public class IndicadoresFiltroViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "O identificador do ponto de coleta deve ser positivo.")]
    public int? PontoColetaId { get; set; }

    public DateTime? DataInicioUtc { get; set; }
    public DateTime? DataFimUtc { get; set; }
}

public class EstoquePorTipoResiduoViewModel
{
    public int TipoResiduoId { get; init; }
    public string TipoResiduoNome { get; init; } = string.Empty;
    public string Categoria { get; init; } = string.Empty;
    public bool Reciclavel { get; init; }
    public bool Perigoso { get; init; }
    public decimal QuantidadeArmazenadaKg { get; init; }
}

public class EstoqueAtualIndicadoresViewModel
{
    public int TotalPontosColeta { get; init; }
    public int TotalPontosAtivos { get; init; }
    public decimal CapacidadeTotalPontosAtivosKg { get; init; }
    public decimal QuantidadeAtualmenteArmazenadaKg { get; init; }
    public decimal PercentualOcupacaoGlobal { get; init; }
    public int TotalAlertasAtivos { get; init; }
    public int TotalAlertasCriticos { get; init; }
    public IReadOnlyCollection<EstoquePorTipoResiduoViewModel> QuantidadeArmazenadaPorTipoResiduo { get; init; } = Array.Empty<EstoquePorTipoResiduoViewModel>();
}

public class MovimentacaoPeriodoIndicadoresViewModel
{
    public DateTime? DataInicioUtc { get; init; }
    public DateTime? DataFimUtc { get; init; }
    public decimal QuantidadeDepositadaKg { get; init; }
    public decimal QuantidadeColetadaKg { get; init; }
    public decimal QuantidadeEfetivamenteRecicladaKg { get; init; }
    public decimal PercentualReciclagemSobreColetado { get; init; }
}

public class IndicadoresEsgViewModel
{
    public int? FiltroPontoColetaId { get; init; }
    public DateTime GeradoEmUtc { get; init; } = DateTime.UtcNow;
    public EstoqueAtualIndicadoresViewModel EstoqueAtual { get; init; } = null!;
    public MovimentacaoPeriodoIndicadoresViewModel MovimentacaoPeriodo { get; init; } = null!;
}
