namespace EcoTrack.API.Models;

public class AlertaAmbiental
{
    public int Id { get; set; }
    public int PontoColetaId { get; set; }
    public string TipoAlerta { get; set; } = string.Empty;
    public string Mensagem { get; set; } = string.Empty;
    public NivelSeveridadeAlerta NivelSeveridade { get; set; } = NivelSeveridadeAlerta.Media;
    public StatusAlerta Status { get; set; } = StatusAlerta.Aberto;
    public DateTime DataCriacaoUtc { get; set; } = DateTime.UtcNow;
    public DateTime? DataResolucaoUtc { get; set; }

    /// <summary>
    /// Identificador opcional do depósito que originou o alerta (usado para rastreabilidade de resíduos perigosos).
    /// </summary>
    public int? DepositoResiduoId { get; set; }

    /// <summary>
    /// Token de concorrência otimista (rowversion do SQL Server) para proteger atualizações simultâneas do alerta.
    /// </summary>
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public PontoColeta PontoColeta { get; set; } = null!;
    public DepositoResiduo? DepositoResiduo { get; set; }
}
