using EcoTrack.API.Data;
using EcoTrack.API.Interfaces;
using EcoTrack.API.Models;
using EcoTrack.API.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace EcoTrack.API.Repositories;

public class AlertaRepository : IAlertaRepository
{
    private static readonly string[] TiposAlertaCapacidade = { "CapacidadeAlta", "CapacidadeCritica" };
    private readonly EcoTrackDbContext _context;

    public AlertaRepository(EcoTrackDbContext context)
    {
        _context = context;
    }

    public async Task<PagedResultViewModel<AlertaAmbientalViewModel>> ListarPaginadoAsync(
        AlertaFiltroViewModel filtro,
        CancellationToken cancellationToken)
    {
        var query = _context.AlertasAmbientais.AsNoTracking();

        if (filtro.PontoColetaId.HasValue)
            query = query.Where(a => a.PontoColetaId == filtro.PontoColetaId.Value);

        if (filtro.Severidade.HasValue)
            query = query.Where(a => a.NivelSeveridade == filtro.Severidade.Value);

        if (!string.IsNullOrWhiteSpace(filtro.TipoAlerta))
        {
            var tipo = filtro.TipoAlerta.Trim();
            query = query.Where(a => a.TipoAlerta == tipo);
        }

        if (filtro.Status.HasValue)
            query = query.Where(a => a.Status == filtro.Status.Value);

        var totalItems = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(a =>
                a.NivelSeveridade == NivelSeveridadeAlerta.Critica ? 4 :
                a.NivelSeveridade == NivelSeveridadeAlerta.Alta ? 3 :
                a.NivelSeveridade == NivelSeveridadeAlerta.Media ? 2 : 1)
            .ThenByDescending(a => a.DataCriacaoUtc)
            .ThenByDescending(a => a.Id)
            .Skip(filtro.Skip)
            .Take(filtro.PageSize)
            .Select(a => new AlertaAmbientalViewModel
            {
                Id = a.Id,
                PontoColetaId = a.PontoColetaId,
                PontoColetaNome = a.PontoColeta.Nome,
                DepositoResiduoId = a.DepositoResiduoId,
                TipoAlerta = a.TipoAlerta,
                Mensagem = a.Mensagem,
                NivelSeveridade = a.NivelSeveridade.ToString(),
                Status = a.Status.ToString(),
                DataCriacaoUtc = a.DataCriacaoUtc,
                DataResolucaoUtc = a.DataResolucaoUtc
            })
            .ToListAsync(cancellationToken);

        return PagedResultViewModel<AlertaAmbientalViewModel>.Create(items, filtro.Page, filtro.PageSize, totalItems);
    }

    public Task<AlertaAmbiental?> ObterPorIdComDetalhesParaAtualizacaoAsync(
        int id,
        CancellationToken cancellationToken)
    {
        return _context.AlertasAmbientais
            .Include(a => a.PontoColeta)
            .Include(a => a.DepositoResiduo)
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
    }

    public Task<AlertaAmbiental?> ObterAlertaCapacidadeAtivoPorPontoAsync(
        int pontoColetaId,
        CancellationToken cancellationToken)
    {
        return _context.AlertasAmbientais
            .FirstOrDefaultAsync(
                a => a.PontoColetaId == pontoColetaId &&
                     a.Status != StatusAlerta.Resolvido &&
                     TiposAlertaCapacidade.Contains(a.TipoAlerta),
                cancellationToken);
    }

    public Task<List<AlertaAmbiental>> ListarAlertasCapacidadeAtivosPorPontoAsync(
        int pontoColetaId,
        CancellationToken cancellationToken)
    {
        return _context.AlertasAmbientais
            .Where(a => a.PontoColetaId == pontoColetaId &&
                        a.Status != StatusAlerta.Resolvido &&
                        TiposAlertaCapacidade.Contains(a.TipoAlerta))
            .ToListAsync(cancellationToken);
    }

    public void Adicionar(AlertaAmbiental alerta)
    {
        _context.AlertasAmbientais.Add(alerta);
    }
}
