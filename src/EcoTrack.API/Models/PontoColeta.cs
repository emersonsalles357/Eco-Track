namespace EcoTrack.API.Models;

public class PontoColeta
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Endereco { get; set; } = string.Empty;
    public decimal CapacidadeMaximaKg { get; set; }
    public decimal QuantidadeArmazenadaKg { get; set; }
    public StatusPontoColeta Status { get; set; } = StatusPontoColeta.Ativo;
    public DateTime DataCadastroUtc { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Token de concorrência otimista (rowversion do SQL Server) para proteger atualizações concorrentes de capacidade.
    /// </summary>
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public ICollection<DepositoResiduo> Depositos { get; set; } = new List<DepositoResiduo>();
    public ICollection<ColetaResiduo> Coletas { get; set; } = new List<ColetaResiduo>();
    public ICollection<AlertaAmbiental> Alertas { get; set; } = new List<AlertaAmbiental>();
}
