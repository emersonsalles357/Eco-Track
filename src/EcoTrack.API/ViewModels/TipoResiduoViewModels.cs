using System.ComponentModel.DataAnnotations;

namespace EcoTrack.API.ViewModels;

public class TipoResiduoFiltroViewModel : PaginationQueryViewModel
{
    [StringLength(100, ErrorMessage = "O filtro de nome deve ter no máximo 100 caracteres.")]
    public string? Nome { get; set; }

    [StringLength(80, ErrorMessage = "O filtro de categoria deve ter no máximo 80 caracteres.")]
    public string? Categoria { get; set; }

    public bool? Reciclavel { get; set; }

    public bool? Perigoso { get; set; }
}

public class TipoResiduoViewModel
{
    public int Id { get; init; }
    public string Nome { get; init; } = string.Empty;
    public string Categoria { get; init; } = string.Empty;
    public bool Reciclavel { get; init; }
    public bool Perigoso { get; init; }
    public string OrientacaoDescarte { get; init; } = string.Empty;
}
