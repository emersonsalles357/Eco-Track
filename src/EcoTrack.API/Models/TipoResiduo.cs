namespace EcoTrack.API.Models;

public class TipoResiduo
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Categoria { get; set; } = string.Empty;
    public bool Reciclavel { get; set; }
    public bool Perigoso { get; set; }
    public string OrientacaoDescarte { get; set; } = string.Empty;

    public ICollection<DepositoResiduo> Depositos { get; set; } = new List<DepositoResiduo>();
    public ICollection<ColetaResiduo> Coletas { get; set; } = new List<ColetaResiduo>();
}
