using EcoTrack.API.Data;
using EcoTrack.API.Interfaces;
using EcoTrack.API.Models;
using EcoTrack.API.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace EcoTrack.API.Repositories;

public class IndicadoresRepository : IIndicadoresRepository
{
    private readonly EcoTrackDbContext _context;

    public IndicadoresRepository(EcoTrackDbContext context)
    {
        _context = context;
    }

    public async Task<IndicadoresEsgViewModel> CalcularIndicadoresAsync(
        IndicadoresFiltroViewModel filtro,
        CancellationToken cancellationToken)
    {
        var pontosQuery = _context.PontosColeta.AsNoTracking();
        var alertasQuery = _context.AlertasAmbientais.AsNoTracking();
        var depositosTotaisQuery = _context.DepositosResiduo.AsNoTracking();
        var coletasTotaisQuery = _context.ColetasResiduo.AsNoTracking();

        if (filtro.PontoColetaId.HasValue)
        {
            var pontoId = filtro.PontoColetaId.Value;
            pontosQuery = pontosQuery.Where(p => p.Id == pontoId);
            alertasQuery = alertasQuery.Where(a => a.PontoColetaId == pontoId);
            depositosTotaisQuery = depositosTotaisQuery.Where(d => d.PontoColetaId == pontoId);
            coletasTotaisQuery = coletasTotaisQuery.Where(c => c.PontoColetaId == pontoId);
        }

        // 1. Indicadores de estoque atual (agregações no SQL Server)
        var totalPontos = await pontosQuery.CountAsync(cancellationToken);

        var pontosAtivosQuery = pontosQuery.Where(p =>
            p.Status == StatusPontoColeta.Ativo || p.Status == StatusPontoColeta.Lotado);

        var totalPontosAtivos = await pontosAtivosQuery.CountAsync(cancellationToken);
        var capacidadeTotalAtivos = await pontosAtivosQuery
            .SumAsync(p => (decimal?)p.CapacidadeMaximaKg, cancellationToken) ?? 0m;
        var quantidadeArmazenadaAtual = await pontosAtivosQuery
            .SumAsync(p => (decimal?)p.QuantidadeArmazenadaKg, cancellationToken) ?? 0m;

        var percentualOcupacaoGlobal = capacidadeTotalAtivos > 0m
            ? Math.Round((quantidadeArmazenadaAtual / capacidadeTotalAtivos) * 100m, 2)
            : 0m;

        var totalAlertasAtivos = await alertasQuery
            .CountAsync(a => a.Status != StatusAlerta.Resolvido, cancellationToken);

        var totalAlertasCriticos = await alertasQuery
            .CountAsync(a => a.Status != StatusAlerta.Resolvido &&
                             a.NivelSeveridade == NivelSeveridadeAlerta.Critica, cancellationToken);

        // Estoque atual por tipo de resíduo: SUM(Depósitos) - SUM(Coletas) no banco
        var depositosPorTipo = await depositosTotaisQuery
            .GroupBy(d => d.TipoResiduoId)
            .Select(g => new { TipoResiduoId = g.Key, Total = g.Sum(x => x.QuantidadeKg) })
            .ToDictionaryAsync(x => x.TipoResiduoId, x => x.Total, cancellationToken);

        var coletasPorTipo = await coletasTotaisQuery
            .GroupBy(c => c.TipoResiduoId)
            .Select(g => new { TipoResiduoId = g.Key, Total = g.Sum(x => x.QuantidadeColetadaKg) })
            .ToDictionaryAsync(x => x.TipoResiduoId, x => x.Total, cancellationToken);

        var tiposResiduo = await _context.TiposResiduo
            .AsNoTracking()
            .OrderBy(t => t.Nome)
            .Select(t => new { t.Id, t.Nome, t.Categoria, t.Reciclavel, t.Perigoso })
            .ToListAsync(cancellationToken);

        var estoquePorTipo = tiposResiduo
            .Select(t =>
            {
                var dep = depositosPorTipo.GetValueOrDefault(t.Id, 0m);
                var col = coletasPorTipo.GetValueOrDefault(t.Id, 0m);
                var saldo = Math.Max(0m, Math.Round(dep - col, 2));

                return new EstoquePorTipoResiduoViewModel
                {
                    TipoResiduoId = t.Id,
                    TipoResiduoNome = t.Nome,
                    Categoria = t.Categoria,
                    Reciclavel = t.Reciclavel,
                    Perigoso = t.Perigoso,
                    QuantidadeArmazenadaKg = saldo
                };
            })
            .ToList();

        // 2. Indicadores de movimentação no período (agregações no SQL Server)
        var depositosPeriodoQuery = depositosTotaisQuery;
        var coletasPeriodoQuery = coletasTotaisQuery;

        if (filtro.DataInicioUtc.HasValue)
        {
            depositosPeriodoQuery = depositosPeriodoQuery.Where(d => d.DataHoraDepositoUtc >= filtro.DataInicioUtc.Value);
            coletasPeriodoQuery = coletasPeriodoQuery.Where(c => c.DataHoraColetaUtc >= filtro.DataInicioUtc.Value);
        }

        if (filtro.DataFimUtc.HasValue)
        {
            depositosPeriodoQuery = depositosPeriodoQuery.Where(d => d.DataHoraDepositoUtc <= filtro.DataFimUtc.Value);
            coletasPeriodoQuery = coletasPeriodoQuery.Where(c => c.DataHoraColetaUtc <= filtro.DataFimUtc.Value);
        }

        var quantidadeDepositadaPeriodo = await depositosPeriodoQuery
            .SumAsync(d => (decimal?)d.QuantidadeKg, cancellationToken) ?? 0m;

        var quantidadeColetadaPeriodo = await coletasPeriodoQuery
            .SumAsync(c => (decimal?)c.QuantidadeColetadaKg, cancellationToken) ?? 0m;

        // Quantidade efetivamente destinada à reciclagem:
        // Requer material reciclável + destinação efetiva de reciclagem/logística reversa/triagem/cooperativa,
        // excluindo explicitamente aterro, incineração ou descarte final.
        var quantidadeEfetivamenteReciclada = await coletasPeriodoQuery
            .Where(c =>
                c.TipoResiduo.Reciclavel &&
                !c.DestinacaoFinal.Contains("aterro") &&
                !c.DestinacaoFinal.Contains("incinera") &&
                !c.DestinacaoFinal.Contains("descarte") &&
                (c.DestinacaoFinal.Contains("recicla") ||
                 c.DestinacaoFinal.Contains("cooperativa") ||
                 c.DestinacaoFinal.Contains("triagem") ||
                 c.DestinacaoFinal.Contains("logística reversa") ||
                 c.DestinacaoFinal.Contains("logistica reversa") ||
                 c.DestinacaoFinal.Contains("vidraria") ||
                 c.DestinacaoFinal.Contains("metalúrgica") ||
                 c.DestinacaoFinal.Contains("metalurgica") ||
                 c.DestinacaoFinal.Contains("reaproveitamento") ||
                 c.DestinacaoFinal.Contains("reuso")))
            .SumAsync(c => (decimal?)c.QuantidadeColetadaKg, cancellationToken) ?? 0m;

        var percentualReciclagem = quantidadeColetadaPeriodo > 0m
            ? Math.Round((quantidadeEfetivamenteReciclada / quantidadeColetadaPeriodo) * 100m, 2)
            : 0m;

        return new IndicadoresEsgViewModel
        {
            FiltroPontoColetaId = filtro.PontoColetaId,
            GeradoEmUtc = DateTime.UtcNow,
            EstoqueAtual = new EstoqueAtualIndicadoresViewModel
            {
                TotalPontosColeta = totalPontos,
                TotalPontosAtivos = totalPontosAtivos,
                CapacidadeTotalPontosAtivosKg = Math.Round(capacidadeTotalAtivos, 2),
                QuantidadeAtualmenteArmazenadaKg = Math.Round(quantidadeArmazenadaAtual, 2),
                PercentualOcupacaoGlobal = percentualOcupacaoGlobal,
                TotalAlertasAtivos = totalAlertasAtivos,
                TotalAlertasCriticos = totalAlertasCriticos,
                QuantidadeArmazenadaPorTipoResiduo = estoquePorTipo
            },
            MovimentacaoPeriodo = new MovimentacaoPeriodoIndicadoresViewModel
            {
                DataInicioUtc = filtro.DataInicioUtc,
                DataFimUtc = filtro.DataFimUtc,
                QuantidadeDepositadaKg = Math.Round(quantidadeDepositadaPeriodo, 2),
                QuantidadeColetadaKg = Math.Round(quantidadeColetadaPeriodo, 2),
                QuantidadeEfetivamenteRecicladaKg = Math.Round(quantidadeEfetivamenteReciclada, 2),
                PercentualReciclagemSobreColetado = percentualReciclagem
            }
        };
    }
}
