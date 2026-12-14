using System.ComponentModel.DataAnnotations;
using EcoTrack.API.Models;

namespace EcoTrack.API.ViewModels;

public class AlertaFiltroViewModel : PaginationQueryViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "O identificador do ponto de coleta deve ser positivo.")]
    public int? PontoColetaId { get; set; }

    [EnumDataType(typeof(NivelSeveridadeAlerta), ErrorMessage = "Nível de severidade inválido.")]
    public NivelSeveridadeAlerta? Severidade { get; set; }

    [StringLength(80, ErrorMessage = "O tipo do alerta deve ter no máximo 80 caracteres.")]
    public string? TipoAlerta { get; set; }

    [EnumDataType(typeof(StatusAlerta), ErrorMessage = "Status do alerta inválido.")]
    public StatusAlerta? Status { get; set; }
}

public class AlertaAmbientalViewModel
{
    public int Id { get; init; }
    public int PontoColetaId { get; init; }
    public string PontoColetaNome { get; init; } = string.Empty;
    public int? DepositoResiduoId { get; init; }
    public string TipoAlerta { get; init; } = string.Empty;
    public string Mensagem { get; init; } = string.Empty;
    public string NivelSeveridade { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public DateTime DataCriacaoUtc { get; init; }
    public DateTime? DataResolucaoUtc { get; init; }
}

public class ResolverAlertaResultadoViewModel
{
    public AlertaAmbientalViewModel Alerta { get; init; } = null!;
    public bool JaEstavaResolvido { get; init; }
    public string MensagemOperacao { get; init; } = string.Empty;
}
