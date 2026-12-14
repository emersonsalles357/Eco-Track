namespace EcoTrack.API.Models;

public class DepositoResiduo
{
    public int Id { get; set; }
    public int PontoColetaId { get; set; }
    public int TipoResiduoId { get; set; }
    public decimal QuantidadeKg { get; set; }
    public DateTime DataHoraDepositoUtc { get; set; } = DateTime.UtcNow;
    public string? Observacoes { get; set; }

    public PontoColeta PontoColeta { get; set; } = null!;
    public TipoResiduo TipoResiduo { get; set; } = null!;
}
