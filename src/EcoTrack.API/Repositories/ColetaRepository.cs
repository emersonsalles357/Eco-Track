using EcoTrack.API.Data;
using EcoTrack.API.Interfaces;
using EcoTrack.API.Models;
using EcoTrack.API.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace EcoTrack.API.Repositories;

public class ColetaRepository : IColetaRepository
{
    private readonly EcoTrackDbContext _context;

    public ColetaRepository(EcoTrackDbContext context)
    {
        _context = context;
    }

    public async Task<PagedResultViewModel<ColetaResiduoViewModel>> ListarPaginadoAsync(
        ColetaFiltroViewModel filtro,
        CancellationToken cancellationToken)
    {
        var query = _context.ColetasResiduo.AsNoTracking();

        if (filtro.PontoColetaId.HasValue)
            query = query.Where(c => c.PontoColetaId == filtro.PontoColetaId.Value);

        if (filtro.TipoResiduoId.HasValue)
            query = query.Where(c => c.TipoResiduoId == filtro.TipoResiduoId.Value);

        if (filtro.DataInicioUtc.HasValue)
            query = query.Where(c => c.DataHoraColetaUtc >= filtro.DataInicioUtc.Value);

        if (filtro.DataFimUtc.HasValue)
            query = query.Where(c => c.DataHoraColetaUtc <= filtro.DataFimUtc.Value);

        if (!string.IsNullOrWhiteSpace(filtro.DestinacaoFinal))
        {
            var destino = filtro.DestinacaoFinal.Trim();
            query = query.Where(c => c.DestinacaoFinal.Contains(destino));
        }

        var totalItems = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(c => c.DataHoraColetaUtc)
            .ThenByDescending(c => c.Id)
            .Skip(filtro.Skip)
            .Take(filtro.PageSize)
            .Select(c => new ColetaResiduoViewModel
            {
                Id = c.Id,
                PontoColetaId = c.PontoColetaId,
                PontoColetaNome = c.PontoColeta.Nome,
                TipoResiduoId = c.TipoResiduoId,
                TipoResiduoNome = c.TipoResiduo.Nome,
                QuantidadeColetadaKg = c.QuantidadeColetadaKg,
                DataHoraColetaUtc = c.DataHoraColetaUtc,
                DestinacaoFinal = c.DestinacaoFinal,
                ResponsavelColeta = c.ResponsavelColeta,
                Observacoes = c.Observacoes
            })
            .ToListAsync(cancellationToken);

        return PagedResultViewModel<ColetaResiduoViewModel>.Create(items, filtro.Page, filtro.PageSize, totalItems);
    }

    public async Task<decimal> SomarColetadoPorPontoETipoAsync(
        int pontoColetaId,
        int tipoResiduoId,
        CancellationToken cancellationToken)
    {
        return await _context.ColetasResiduo
            .AsNoTracking()
            .Where(c => c.PontoColetaId == pontoColetaId && c.TipoResiduoId == tipoResiduoId)
            .SumAsync(c => (decimal?)c.QuantidadeColetadaKg, cancellationToken) ?? 0m;
    }

    public async Task<decimal> SomarColetadoPerigosoPorPontoAsync(
        int pontoColetaId,
        CancellationToken cancellationToken)
    {
        return await _context.ColetasResiduo
            .AsNoTracking()
            .Where(c => c.PontoColetaId == pontoColetaId && c.TipoResiduo.Perigoso)
            .SumAsync(c => (decimal?)c.QuantidadeColetadaKg, cancellationToken) ?? 0m;
    }

    public void Adicionar(ColetaResiduo coleta)
    {
        _context.ColetasResiduo.Add(coleta);
    }
}
