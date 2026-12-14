using System.ComponentModel.DataAnnotations;
using EcoTrack.API.ViewModels.Validation;

namespace EcoTrack.API.ViewModels;

public class DepositoFiltroViewModel : PaginationQueryViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "O identificador do ponto de coleta deve ser positivo.")]
    public int? PontoColetaId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "O identificador do tipo de resíduo deve ser positivo.")]
    public int? TipoResiduoId { get; set; }

    public DateTime? DataInicioUtc { get; set; }
    public DateTime? DataFimUtc { get; set; }
    public bool? Reciclavel { get; set; }
    public bool? Perigoso { get; set; }
}

public class RegistrarDepositoViewModel
{
    [Required(ErrorMessage = "O ponto de coleta é obrigatório.")]
    [Range(1, int.MaxValue, ErrorMessage = "O identificador do ponto de coleta deve ser positivo.")]
    public int PontoColetaId { get; set; }

    [Required(ErrorMessage = "O tipo de resíduo é obrigatório.")]
    [Range(1, int.MaxValue, ErrorMessage = "O identificador do tipo de resíduo deve ser positivo.")]
    public int TipoResiduoId { get; set; }

    [Required(ErrorMessage = "A quantidade em quilogramas é obrigatória.")]
    [DecimalRangeInvariant("0.01", "9999999999.99", ErrorMessage = "A quantidade deve estar entre 0.01 kg e 9999999999.99 kg.")]
    [MaxDecimalPlaces(2)]
    public decimal QuantidadeKg { get; set; }

    [StringLength(500, ErrorMessage = "As observações devem ter no máximo 500 caracteres.")]
    public string? Observacoes { get; set; }
}

public class DepositoResiduoViewModel
{
    public int Id { get; init; }
    public int PontoColetaId { get; init; }
    public string PontoColetaNome { get; init; } = string.Empty;
    public int TipoResiduoId { get; init; }
    public string TipoResiduoNome { get; init; } = string.Empty;
    public string Categoria { get; init; } = string.Empty;
    public bool Reciclavel { get; init; }
    public bool Perigoso { get; init; }
    public decimal QuantidadeKg { get; init; }
    public DateTime DataHoraDepositoUtc { get; init; }
    public string? Observacoes { get; init; }
}

public class DepositoRegistradoViewModel
{
    public int Id { get; init; }
    public DepositoResiduoViewModel Deposito { get; init; } = null!;
    public PontoColetaViewModel PontoColetaAtualizado { get; init; } = null!;
    public IReadOnlyCollection<AlertaAmbientalViewModel> AlertasGeradosOuAtualizados { get; init; } = Array.Empty<AlertaAmbientalViewModel>();
}
