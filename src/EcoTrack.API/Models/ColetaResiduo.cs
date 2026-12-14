namespace EcoTrack.API.Models;

public class ColetaResiduo
{
    public int Id { get; set; }
    public int PontoColetaId { get; set; }
    public int TipoResiduoId { get; set; }
    public decimal QuantidadeColetadaKg { get; set; }
    public DateTime DataHoraColetaUtc { get; set; } = DateTime.UtcNow;
    public string DestinacaoFinal { get; set; } = string.Empty;
    public string ResponsavelColeta { get; set; } = string.Empty;
    public string? Observacoes { get; set; }

    public PontoColeta PontoColeta { get; set; } = null!;
    public TipoResiduo TipoResiduo { get; set; } = null!;
}
