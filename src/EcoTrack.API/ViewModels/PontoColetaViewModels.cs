using System.ComponentModel.DataAnnotations;
using EcoTrack.API.Models;
using EcoTrack.API.ViewModels.Validation;

namespace EcoTrack.API.ViewModels;

public class PontoColetaFiltroViewModel : PaginationQueryViewModel
{
    [StringLength(150, ErrorMessage = "O filtro de nome deve ter no máximo 150 caracteres.")]
    public string? Nome { get; set; }

    [EnumDataType(typeof(StatusPontoColeta), ErrorMessage = "Status do ponto de coleta inválido.")]
    public StatusPontoColeta? Status { get; set; }

    [DecimalRangeInvariant("0", "100", ErrorMessage = "O percentual mínimo de ocupação deve estar entre 0 e 100.")]
    [MaxDecimalPlaces(2)]
    public decimal? PercentualMinimoOcupacao { get; set; }
}

public class PontoColetaViewModel
{
    public int Id { get; init; }
    public string Nome { get; init; } = string.Empty;
    public string Endereco { get; init; } = string.Empty;
    public decimal CapacidadeMaximaKg { get; init; }
    public decimal QuantidadeArmazenadaKg { get; init; }
    public string Status { get; init; } = string.Empty;
    public DateTime DataCadastroUtc { get; init; }

    public decimal CapacidadeDisponivelKg => Math.Max(0m, Math.Round(CapacidadeMaximaKg - QuantidadeArmazenadaKg, 2));

    public decimal PercentualOcupacao => CapacidadeMaximaKg > 0
        ? Math.Round((QuantidadeArmazenadaKg / CapacidadeMaximaKg) * 100m, 2)
        : 0m;

    public string SituacaoOperacional => PercentualOcupacao >= 100m
        ? "Lotado"
        : PercentualOcupacao >= 80m
            ? "Atenção"
            : "Normal";
}
