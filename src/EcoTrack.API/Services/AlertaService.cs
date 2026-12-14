using EcoTrack.API.Data;
using EcoTrack.API.Interfaces;
using EcoTrack.API.Models;
using EcoTrack.API.Models.Exceptions;
using EcoTrack.API.Security;
using EcoTrack.API.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace EcoTrack.API.Services;

public class AlertaService : IAlertaService
{
    private readonly EcoTrackDbContext _context;
    private readonly IAlertaRepository _alertaRepository;
    private readonly IDepositoRepository _depositoRepository;
    private readonly IColetaRepository _coletaRepository;
    private readonly ICurrentUserAccessor _currentUser;
    private readonly ILogger<AlertaService> _logger;

    public AlertaService(
        EcoTrackDbContext context,
        IAlertaRepository alertaRepository,
        IDepositoRepository depositoRepository,
        IColetaRepository coletaRepository,
        ICurrentUserAccessor currentUser,
        ILogger<AlertaService> logger)
    {
        _context = context;
        _alertaRepository = alertaRepository;
        _depositoRepository = depositoRepository;
        _coletaRepository = coletaRepository;
        _currentUser = currentUser;
        _logger = logger;
    }

    public Task<PagedResultViewModel<AlertaAmbientalViewModel>> ListarAlertasAsync(
        AlertaFiltroViewModel filtro,
        CancellationToken cancellationToken)
    {
        return _alertaRepository.ListarPaginadoAsync(filtro, cancellationToken);
    }

    public async Task<ResolverAlertaResultadoViewModel> ResolverAlertaAsync(
        int id,
        CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            throw new BusinessValidationException("O identificador do alerta deve ser positivo.");
        }

        var alerta = await _alertaRepository.ObterPorIdComDetalhesParaAtualizacaoAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Alerta ambiental com ID {id} não encontrado.");

        // Comportamento idempotente: alerta já resolvido retorna HTTP 200 preservando o histórico original
        if (alerta.Status == StatusAlerta.Resolvido)
        {
            return new ResolverAlertaResultadoViewModel
            {
                Alerta = MapearViewModel(alerta),
                JaEstavaResolvido = true,
                MensagemOperacao = "O alerta já estava resolvido; histórico e data de resolução originais preservados."
            };
        }

        // Validação da condição ambiental antes de permitir encerramento
        if (alerta.TipoAlerta is "CapacidadeAlta" or "CapacidadeCritica")
        {
            var ocupacaoAtual = alerta.PontoColeta.CapacidadeMaximaKg > 0m
                ? Math.Round((alerta.PontoColeta.QuantidadeArmazenadaKg / alerta.PontoColeta.CapacidadeMaximaKg) * 100m, 2)
                : 0m;

            if (ocupacaoAtual >= 80m)
            {
                throw new ConflictException(
                    $"Não é possível resolver o alerta de capacidade do ponto '{alerta.PontoColeta.Nome}' enquanto a ocupação permanecer em {ocupacaoAtual:F2}% (>= 80%). Realize uma coleta primeiro.");
            }
        }
        else if (alerta.TipoAlerta == "ResiduoPerigoso")
        {
            decimal saldoPerigoso;
            if (alerta.DepositoResiduo is not null)
            {
                var dep = await _depositoRepository.SomarDepositadoPorPontoETipoAsync(
                    alerta.PontoColetaId, alerta.DepositoResiduo.TipoResiduoId, cancellationToken);
                var col = await _coletaRepository.SomarColetadoPorPontoETipoAsync(
                    alerta.PontoColetaId, alerta.DepositoResiduo.TipoResiduoId, cancellationToken);
                saldoPerigoso = Math.Round(dep - col, 2);
            }
            else
            {
                // Alerta histórico sem DepositoResiduoId (anterior à migration incremental da M2):
                // valida saldo consolidado de resíduos perigosos no ponto sem fabricar vínculo histórico.
                var dep = await _depositoRepository.SomarDepositadoPerigosoPorPontoAsync(
                    alerta.PontoColetaId, cancellationToken);
                var col = await _coletaRepository.SomarColetadoPerigosoPorPontoAsync(
                    alerta.PontoColetaId, cancellationToken);
                saldoPerigoso = Math.Round(dep - col, 2);
            }

            if (saldoPerigoso > 0m)
            {
                throw new ConflictException(
                    $"Não é possível resolver o alerta de resíduo perigoso em '{alerta.PontoColeta.Nome}' enquanto houver {saldoPerigoso:F2} kg de resíduo perigoso pendente de coleta/logística reversa.");
            }
        }

        alerta.Status = StatusAlerta.Resolvido;
        alerta.DataResolucaoUtc = DateTime.UtcNow;

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            _logger.LogWarning(
                "Conflito de concorrência ao resolver alerta: alertaId={AlertaId} userId={UserId} role={Role} traceId={TraceId} timestampUtc={TimestampUtc}",
                alerta.Id,
                _currentUser.UserId,
                _currentUser.Role,
                _currentUser.TraceId,
                DateTime.UtcNow);
            throw new ConflictException(
                "Conflito de concorrência detectado ao resolver o alerta ambiental. Consulte o estado atual e tente novamente.");
        }

        _logger.LogInformation(
            "Alerta ambiental resolvido manualmente: alertaId={AlertaId} tipoAlerta={TipoAlerta} pontoColetaId={PontoColetaId} userId={UserId} role={Role} traceId={TraceId} timestampUtc={TimestampUtc}",
            alerta.Id,
            alerta.TipoAlerta,
            alerta.PontoColetaId,
            _currentUser.UserId,
            _currentUser.Role,
            _currentUser.TraceId,
            alerta.DataResolucaoUtc);

        return new ResolverAlertaResultadoViewModel
        {
            Alerta = MapearViewModel(alerta),
            JaEstavaResolvido = false,
            MensagemOperacao = "Alerta ambiental resolvido com sucesso."
        };
    }

    private static AlertaAmbientalViewModel MapearViewModel(AlertaAmbiental alerta)
    {
        return new AlertaAmbientalViewModel
        {
            Id = alerta.Id,
            PontoColetaId = alerta.PontoColetaId,
            PontoColetaNome = alerta.PontoColeta.Nome,
            DepositoResiduoId = alerta.DepositoResiduoId,
            TipoAlerta = alerta.TipoAlerta,
            Mensagem = alerta.Mensagem,
            NivelSeveridade = alerta.NivelSeveridade.ToString(),
            Status = alerta.Status.ToString(),
            DataCriacaoUtc = alerta.DataCriacaoUtc,
            DataResolucaoUtc = alerta.DataResolucaoUtc
        };
    }
}
