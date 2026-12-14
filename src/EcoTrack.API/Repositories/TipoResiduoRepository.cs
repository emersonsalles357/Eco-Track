using EcoTrack.API.Data;
using EcoTrack.API.Interfaces;
using EcoTrack.API.Models;
using EcoTrack.API.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace EcoTrack.API.Repositories;

public class TipoResiduoRepository : ITipoResiduoRepository
{
    private readonly EcoTrackDbContext _context;

    public TipoResiduoRepository(EcoTrackDbContext context)
    {
        _context = context;
    }

    public async Task<PagedResultViewModel<TipoResiduoViewModel>> ListarPaginadoAsync(
        TipoResiduoFiltroViewModel filtro,
        CancellationToken cancellationToken)
    {
        var query = _context.TiposResiduo.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filtro.Nome))
        {
            var nomeTermo = filtro.Nome.Trim();
            query = query.Where(t => t.Nome.Contains(nomeTermo));
        }

        if (!string.IsNullOrWhiteSpace(filtro.Categoria))
        {
            var categoriaTermo = filtro.Categoria.Trim();
            query = query.Where(t => t.Categoria.Contains(categoriaTermo));
        }

        if (filtro.Reciclavel.HasValue)
        {
            query = query.Where(t => t.Reciclavel == filtro.Reciclavel.Value);
        }

        if (filtro.Perigoso.HasValue)
        {
            query = query.Where(t => t.Perigoso == filtro.Perigoso.Value);
        }

        var totalItems = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(t => t.Nome)
            .ThenBy(t => t.Id)
            .Skip(filtro.Skip)
            .Take(filtro.PageSize)
            .Select(t => new TipoResiduoViewModel
            {
                Id = t.Id,
                Nome = t.Nome,
                Categoria = t.Categoria,
                Reciclavel = t.Reciclavel,
                Perigoso = t.Perigoso,
                OrientacaoDescarte = t.OrientacaoDescarte
            })
            .ToListAsync(cancellationToken);

        return PagedResultViewModel<TipoResiduoViewModel>.Create(items, filtro.Page, filtro.PageSize, totalItems);
    }

    public Task<TipoResiduo?> ObterPorIdAsync(int id, CancellationToken cancellationToken)
    {
        return _context.TiposResiduo.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
    }
}
