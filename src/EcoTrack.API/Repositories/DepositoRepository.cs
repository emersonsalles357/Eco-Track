using EcoTrack.API.Data;
using EcoTrack.API.Interfaces;
using EcoTrack.API.Models;
using EcoTrack.API.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace EcoTrack.API.Repositories;

public class DepositoRepository : IDepositoRepository
{
    private readonly EcoTrackDbContext _context;

    public DepositoRepository(EcoTrackDbContext context)
    {
        _context = context;
    }

    public async Task<PagedResultViewModel<DepositoResiduoViewModel>> ListarPaginadoAsync(
        DepositoFiltroViewModel filtro,
        CancellationToken cancellationToken)
    {
        var query = _context.DepositosResiduo.AsNoTracking();

        if (filtro.PontoColetaId.HasValue)
            query = query.Where(d => d.PontoColetaId == filtro.PontoColetaId.Value);

        if (filtro.TipoResiduoId.HasValue)
            query = query.Where(d => d.TipoResiduoId == filtro.TipoResiduoId.Value);

        if (filtro.DataInicioUtc.HasValue)
            query = query.Where(d => d.DataHoraDepositoUtc >= filtro.DataInicioUtc.Value);

        if (filtro.DataFimUtc.HasValue)
            query = query.Where(d => d.DataHoraDepositoUtc <= filtro.DataFimUtc.Value);

        if (filtro.Reciclavel.HasValue)
            query = query.Where(d => d.TipoResiduo.Reciclavel == filtro.Reciclavel.Value);

        if (filtro.Perigoso.HasValue)
            query = query.Where(d => d.TipoResiduo.Perigoso == filtro.Perigoso.Value);

        var totalItems = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(d => d.DataHoraDepositoUtc)
            .ThenByDescending(d => d.Id)
            .Skip(filtro.Skip)
            .Take(filtro.PageSize)
            .Select(d => new DepositoResiduoViewModel
            {
                Id = d.Id,
                PontoColetaId = d.PontoColetaId,
                PontoColetaNome = d.PontoColeta.Nome,
                TipoResiduoId = d.TipoResiduoId,
                TipoResiduoNome = d.TipoResiduo.Nome,
                Categoria = d.TipoResiduo.Categoria,
                Reciclavel = d.TipoResiduo.Reciclavel,
                Perigoso = d.TipoResiduo.Perigoso,
                QuantidadeKg = d.QuantidadeKg,
                DataHoraDepositoUtc = d.DataHoraDepositoUtc,
                Observacoes = d.Observacoes
            })
            .ToListAsync(cancellationToken);

        return PagedResultViewModel<DepositoResiduoViewModel>.Create(items, filtro.Page, filtro.PageSize, totalItems);
    }

    public async Task<decimal> SomarDepositadoPorPontoETipoAsync(
        int pontoColetaId,
        int tipoResiduoId,
        CancellationToken cancellationToken)
    {
        return await _context.DepositosResiduo
            .AsNoTracking()
            .Where(d => d.PontoColetaId == pontoColetaId && d.TipoResiduoId == tipoResiduoId)
            .SumAsync(d => (decimal?)d.QuantidadeKg, cancellationToken) ?? 0m;
    }

    public async Task<decimal> SomarDepositadoPerigosoPorPontoAsync(
        int pontoColetaId,
        CancellationToken cancellationToken)
    {
        return await _context.DepositosResiduo
            .AsNoTracking()
            .Where(d => d.PontoColetaId == pontoColetaId && d.TipoResiduo.Perigoso)
            .SumAsync(d => (decimal?)d.QuantidadeKg, cancellationToken) ?? 0m;
    }

    public void Adicionar(DepositoResiduo deposito)
    {
        _context.DepositosResiduo.Add(deposito);
    }
}
