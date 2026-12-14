namespace EcoTrack.Web.Models;

public sealed class IndicadoresFiltroModel
{
    public int? PontoColetaId { get; set; }
    public DateTime? DataInicioUtc { get; set; }
    public DateTime? DataFimUtc { get; set; }
}

public sealed class EstoquePorTipoResiduoModel
{
    public int TipoResiduoId { get; set; }
    public string TipoResiduoNome { get; set; } = string.Empty;
    public string Categoria { get; set; } = string.Empty;
    public bool Reciclavel { get; set; }
    public bool Perigoso { get; set; }
    public decimal QuantidadeArmazenadaKg { get; set; }
}

public sealed class EstoqueAtualModel
{
    public int TotalPontosColeta { get; set; }
    public int TotalPontosAtivos { get; set; }
    public decimal CapacidadeTotalPontosAtivosKg { get; set; }
    public decimal QuantidadeAtualmenteArmazenadaKg { get; set; }
    public decimal PercentualOcupacaoGlobal { get; set; }
    public int TotalAlertasAtivos { get; set; }
    public int TotalAlertasCriticos { get; set; }
    public List<EstoquePorTipoResiduoModel> QuantidadeArmazenadaPorTipoResiduo { get; set; } = new();
}

public sealed class MovimentacaoPeriodoModel
{
    public DateTime? DataInicioUtc { get; set; }
    public DateTime? DataFimUtc { get; set; }
    public decimal QuantidadeDepositadaKg { get; set; }
    public decimal QuantidadeColetadaKg { get; set; }
    public decimal QuantidadeEfetivamenteRecicladaKg { get; set; }
    public decimal PercentualReciclagemSobreColetado { get; set; }
}

public sealed class IndicadoresEsgModel
{
    public int? FiltroPontoColetaId { get; set; }
    public DateTime GeradoEmUtc { get; set; }
    public EstoqueAtualModel EstoqueAtual { get; set; } = new();
    public MovimentacaoPeriodoModel MovimentacaoPeriodo { get; set; } = new();
}

public sealed class ApiStatusModel
{
    public string Application { get; set; } = string.Empty;
    public string Milestone { get; set; } = string.Empty;
    public string Environment { get; set; } = string.Empty;
    public DateTime ServerTimeUtc { get; set; }
    public string Status { get; set; } = string.Empty;
}
