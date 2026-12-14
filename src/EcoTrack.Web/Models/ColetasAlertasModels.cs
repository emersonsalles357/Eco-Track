using System.ComponentModel.DataAnnotations;

namespace EcoTrack.Web.Models;

public sealed class ColetaFiltroModel
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public int? PontoColetaId { get; set; }
    public int? TipoResiduoId { get; set; }
    public DateTime? DataInicioUtc { get; set; }
    public DateTime? DataFimUtc { get; set; }
    public string? DestinacaoFinal { get; set; }
}

public sealed class RegistrarColetaModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecione um ponto de coleta.")]
    public int PontoColetaId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Selecione um tipo de resíduo.")]
    public int TipoResiduoId { get; set; }

    [Range(typeof(decimal), "0.01", "9999999999.99", ErrorMessage = "Informe uma quantidade coletada maior que 0,00 kg.")]
    public decimal QuantidadeColetadaKg { get; set; }

    [Required(ErrorMessage = "Informe a destinação final.")]
    [StringLength(200, MinimumLength = 3, ErrorMessage = "A destinação final deve ter entre 3 e 200 caracteres.")]
    public string DestinacaoFinal { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe o responsável pela coleta.")]
    [StringLength(150, MinimumLength = 3, ErrorMessage = "O responsável pela coleta deve ter entre 3 e 150 caracteres.")]
    public string ResponsavelColeta { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "As observações devem ter no máximo 500 caracteres.")]
    public string? Observacoes { get; set; }
}

public sealed class ColetaResiduoModel
{
    public int Id { get; set; }
    public int PontoColetaId { get; set; }
    public string PontoColetaNome { get; set; } = string.Empty;
    public int TipoResiduoId { get; set; }
    public string TipoResiduoNome { get; set; } = string.Empty;
    public decimal QuantidadeColetadaKg { get; set; }
    public DateTime DataHoraColetaUtc { get; set; }
    public string DestinacaoFinal { get; set; } = string.Empty;
    public string ResponsavelColeta { get; set; } = string.Empty;
    public string? Observacoes { get; set; }
}

public sealed class ColetaRegistradaModel
{
    public int Id { get; set; }
    public ColetaResiduoModel Coleta { get; set; } = new();
    public PontoColetaModel PontoColetaAtualizado { get; set; } = new();
    public decimal SaldoRestanteTipoResiduoKg { get; set; }
    public List<AlertaAmbientalModel> AlertasResolvidosAutomaticamente { get; set; } = new();
}

public sealed class AlertaFiltroModel
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public int? PontoColetaId { get; set; }
    public string? Severidade { get; set; }
    public string? TipoAlerta { get; set; }
    public string? Status { get; set; }
}

public sealed class AlertaAmbientalModel
{
    public int Id { get; set; }
    public int PontoColetaId { get; set; }
    public string PontoColetaNome { get; set; } = string.Empty;
    public int? DepositoResiduoId { get; set; }
    public string TipoAlerta { get; set; } = string.Empty;
    public string Mensagem { get; set; } = string.Empty;
    public string NivelSeveridade { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime DataCriacaoUtc { get; set; }
    public DateTime? DataResolucaoUtc { get; set; }
}

public sealed class ResolverAlertaResultadoModel
{
    public AlertaAmbientalModel Alerta { get; set; } = new();
    public bool JaEstavaResolvido { get; set; }
    public string MensagemOperacao { get; set; } = string.Empty;
}
