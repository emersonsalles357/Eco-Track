using System.ComponentModel.DataAnnotations;

namespace EcoTrack.Web.Models;

public sealed class PontoColetaFiltroModel
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public string? Nome { get; set; }
    public string? Status { get; set; }
    public decimal? PercentualMinimoOcupacao { get; set; }
}

public sealed class PontoColetaModel
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Endereco { get; set; } = string.Empty;
    public decimal CapacidadeMaximaKg { get; set; }
    public decimal QuantidadeArmazenadaKg { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime DataCadastroUtc { get; set; }
    public decimal CapacidadeDisponivelKg { get; set; }
    public decimal PercentualOcupacao { get; set; }
    public string SituacaoOperacional { get; set; } = string.Empty;
}

public sealed class TipoResiduoFiltroModel
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 100;
    public string? Nome { get; set; }
    public string? Categoria { get; set; }
    public bool? Reciclavel { get; set; }
    public bool? Perigoso { get; set; }
}

public sealed class TipoResiduoModel
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Categoria { get; set; } = string.Empty;
    public bool Reciclavel { get; set; }
    public bool Perigoso { get; set; }
    public string OrientacaoDescarte { get; set; } = string.Empty;
}

public sealed class DepositoFiltroModel
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public int? PontoColetaId { get; set; }
    public int? TipoResiduoId { get; set; }
    public DateTime? DataInicioUtc { get; set; }
    public DateTime? DataFimUtc { get; set; }
    public bool? Reciclavel { get; set; }
    public bool? Perigoso { get; set; }
}

public sealed class RegistrarDepositoModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecione um ponto de coleta.")]
    public int PontoColetaId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Selecione um tipo de resíduo.")]
    public int TipoResiduoId { get; set; }

    [Range(typeof(decimal), "0.01", "9999999999.99", ErrorMessage = "Informe uma quantidade maior que 0,00 kg.")]
    public decimal QuantidadeKg { get; set; }

    [StringLength(500, ErrorMessage = "As observações devem ter no máximo 500 caracteres.")]
    public string? Observacoes { get; set; }
}

public sealed class DepositoResiduoModel
{
    public int Id { get; set; }
    public int PontoColetaId { get; set; }
    public string PontoColetaNome { get; set; } = string.Empty;
    public int TipoResiduoId { get; set; }
    public string TipoResiduoNome { get; set; } = string.Empty;
    public string Categoria { get; set; } = string.Empty;
    public bool Reciclavel { get; set; }
    public bool Perigoso { get; set; }
    public decimal QuantidadeKg { get; set; }
    public DateTime DataHoraDepositoUtc { get; set; }
    public string? Observacoes { get; set; }
}

public sealed class DepositoRegistradoModel
{
    public int Id { get; set; }
    public DepositoResiduoModel Deposito { get; set; } = new();
    public PontoColetaModel PontoColetaAtualizado { get; set; } = new();
    public List<AlertaAmbientalModel> AlertasGeradosOuAtualizados { get; set; } = new();
}
