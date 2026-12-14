using System.ComponentModel.DataAnnotations;
using EcoTrack.API.ViewModels.Validation;

namespace EcoTrack.API.ViewModels;

public class ColetaFiltroViewModel : PaginationQueryViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "O identificador do ponto de coleta deve ser positivo.")]
    public int? PontoColetaId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "O identificador do tipo de resíduo deve ser positivo.")]
    public int? TipoResiduoId { get; set; }

    public DateTime? DataInicioUtc { get; set; }
    public DateTime? DataFimUtc { get; set; }

    [StringLength(200, ErrorMessage = "O filtro de destinação final deve ter no máximo 200 caracteres.")]
    public string? DestinacaoFinal { get; set; }
}

public class RegistrarColetaViewModel
{
    [Required(ErrorMessage = "O ponto de coleta é obrigatório.")]
    [Range(1, int.MaxValue, ErrorMessage = "O identificador do ponto de coleta deve ser positivo.")]
    public int PontoColetaId { get; set; }

    [Required(ErrorMessage = "O tipo de resíduo é obrigatório.")]
    [Range(1, int.MaxValue, ErrorMessage = "O identificador do tipo de resíduo deve ser positivo.")]
    public int TipoResiduoId { get; set; }

    [Required(ErrorMessage = "A quantidade coletada é obrigatória.")]
    [DecimalRangeInvariant("0.01", "9999999999.99", ErrorMessage = "A quantidade coletada deve estar entre 0.01 kg e 9999999999.99 kg.")]
    [MaxDecimalPlaces(2)]
    public decimal QuantidadeColetadaKg { get; set; }

    [Required(ErrorMessage = "A destinação final é obrigatória.")]
    [TrimmedStringLength(3, 200, ErrorMessage = "A destinação final deve ter entre 3 e 200 caracteres úteis.")]
    public string DestinacaoFinal { get; set; } = string.Empty;

    [Required(ErrorMessage = "O responsável pela coleta é obrigatório.")]
    [TrimmedStringLength(3, 150, ErrorMessage = "O responsável pela coleta deve ter entre 3 e 150 caracteres úteis.")]
    public string ResponsavelColeta { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "As observações devem ter no máximo 500 caracteres.")]
    public string? Observacoes { get; set; }
}

public class ColetaResiduoViewModel
{
    public int Id { get; init; }
    public int PontoColetaId { get; init; }
    public string PontoColetaNome { get; init; } = string.Empty;
    public int TipoResiduoId { get; init; }
    public string TipoResiduoNome { get; init; } = string.Empty;
    public decimal QuantidadeColetadaKg { get; init; }
    public DateTime DataHoraColetaUtc { get; init; }
    public string DestinacaoFinal { get; init; } = string.Empty;
    public string ResponsavelColeta { get; init; } = string.Empty;
    public string? Observacoes { get; init; }
}

public class ColetaRegistradaViewModel
{
    public int Id { get; init; }
    public ColetaResiduoViewModel Coleta { get; init; } = null!;
    public PontoColetaViewModel PontoColetaAtualizado { get; init; } = null!;
    public decimal SaldoRestanteTipoResiduoKg { get; init; }
    public IReadOnlyCollection<AlertaAmbientalViewModel> AlertasResolvidosAutomaticamente { get; init; } = Array.Empty<AlertaAmbientalViewModel>();
}
