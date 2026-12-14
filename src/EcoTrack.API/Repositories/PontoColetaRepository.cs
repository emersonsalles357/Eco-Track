using EcoTrack.API.Data;
using EcoTrack.API.Interfaces;
using EcoTrack.API.Models;
using EcoTrack.API.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace EcoTrack.API.Repositories;

public class PontoColetaRepository : IPontoColetaRepository
{
    private readonly EcoTrackDbContext _context;

    public PontoColetaRepository(EcoTrackDbContext context)
    {
        _context = context;
    }

    public async Task<PagedResultViewModel<PontoColetaViewModel>> ListarPaginadoAsync(
        PontoColetaFiltroViewModel filtro,
        CancellationToken cancellationToken)
    {
        var query = _context.PontosColeta.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filtro.Nome))
        {
            var nomeTermo = filtro.Nome.Trim();
            query = query.Where(p => p.Nome.Contains(nomeTermo));
        }

        if (filtro.Status.HasValue)
        {
            query = query.Where(p => p.Status == filtro.Status.Value);
        }

        if (filtro.PercentualMinimoOcupacao.HasValue)
        {
            var minimo = filtro.PercentualMinimoOcupacao.Value;
            query = query.Where(p => (p.QuantidadeArmazenadaKg * 100m / p.CapacidadeMaximaKg) >= minimo);
        }

        var totalItems = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(p => p.Nome)
            .ThenBy(p => p.Id)
            .Skip(filtro.Skip)
            .Take(filtro.PageSize)
            .Select(p => new PontoColetaViewModel
            {
                Id = p.Id,
                Nome = p.Nome,
                Endereco = p.Endereco,
                CapacidadeMaximaKg = p.CapacidadeMaximaKg,
                QuantidadeArmazenadaKg = p.QuantidadeArmazenadaKg,
                Status = p.Status.ToString(),
                DataCadastroUtc = p.DataCadastroUtc
            })
            .ToListAsync(cancellationToken);

        return PagedResultViewModel<PontoColetaViewModel>.Create(items, filtro.Page, filtro.PageSize, totalItems);
    }

    public Task<PontoColeta?> ObterPorIdParaAtualizacaoAsync(int id, CancellationToken cancellationToken)
    {
        return _context.PontosColeta.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    public Task<bool> ExisteAsync(int id, CancellationToken cancellationToken)
    {
        return _context.PontosColeta.AsNoTracking().AnyAsync(p => p.Id == id, cancellationToken);
    }
}
