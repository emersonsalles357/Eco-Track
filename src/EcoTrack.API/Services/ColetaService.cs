using System.Data;
using EcoTrack.API.Data;
using EcoTrack.API.Interfaces;
using EcoTrack.API.Models;
using EcoTrack.API.Models.Exceptions;
using EcoTrack.API.Security;
using EcoTrack.API.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace EcoTrack.API.Services;

public class ColetaService : IColetaService
{
    private readonly EcoTrackDbContext _context;
    private readonly IPontoColetaRepository _pontoRepository;
    private readonly ITipoResiduoRepository _tipoResiduoRepository;
    private readonly IDepositoRepository _depositoRepository;
    private readonly IColetaRepository _coletaRepository;
    private readonly IAlertaRepository _alertaRepository;
    private readonly ICurrentUserAccessor _currentUser;
    private readonly ILogger<ColetaService> _logger;

    public ColetaService(
        EcoTrackDbContext context,
        IPontoColetaRepository pontoRepository,
        ITipoResiduoRepository tipoResiduoRepository,
        IDepositoRepository depositoRepository,
        IColetaRepository coletaRepository,
        IAlertaRepository alertaRepository,
        ICurrentUserAccessor currentUser,
        ILogger<ColetaService> logger)
    {
        _context = context;
        _pontoRepository = pontoRepository;
        _tipoResiduoRepository = tipoResiduoRepository;
        _depositoRepository = depositoRepository;
        _coletaRepository = coletaRepository;
        _alertaRepository = alertaRepository;
        _currentUser = currentUser;
        _logger = logger;
    }

    public Task<PagedResultViewModel<ColetaResiduoViewModel>> ListarColetasAsync(
        ColetaFiltroViewModel filtro,
        CancellationToken cancellationToken)
    {
        PeriodoConsultaValidator.Validar(filtro.DataInicioUtc, filtro.DataFimUtc);
        return _coletaRepository.ListarPaginadoAsync(filtro, cancellationToken);
    }

    public async Task<ColetaRegistradaViewModel> RegistrarColetaAsync(
        RegistrarColetaViewModel request,
        CancellationToken cancellationToken)
    {
        if (request.QuantidadeColetadaKg <= 0m)
        {
            throw new BusinessValidationException("A quantidade coletada deve ser maior que zero.");
        }

        var strategy = _context.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken);

            try
            {
                var ponto = await _pontoRepository.ObterPorIdParaAtualizacaoAsync(request.PontoColetaId, cancellationToken)
                    ?? throw new NotFoundException($"Ponto de coleta com ID {request.PontoColetaId} não encontrado.");

                var tipoResiduo = await _tipoResiduoRepository.ObterPorIdAsync(request.TipoResiduoId, cancellationToken)
                    ?? throw new NotFoundException($"Tipo de resíduo com ID {request.TipoResiduoId} não encontrado.");

                if (ponto.Status == StatusPontoColeta.Inativo)
                {
                    throw new ConflictException(
                        $"O ponto de coleta '{ponto.Nome}' está inativo e não permite registro de coleta.");
                }

                var quantidadeColetar = Math.Round(request.QuantidadeColetadaKg, 2);

                if (quantidadeColetar > ponto.QuantidadeArmazenadaKg)
                {
                    throw new ConflictException(
                        $"Saldo total insuficiente em '{ponto.Nome}'. Armazenado: {ponto.QuantidadeArmazenadaKg:F2} kg; solicitado: {quantidadeColetar:F2} kg.");
                }

                // RN04 — Saldo específico por ponto de coleta e tipo de resíduo
                var totalDepositadoTipo = await _depositoRepository.SomarDepositadoPorPontoETipoAsync(
                    ponto.Id, tipoResiduo.Id, cancellationToken);
                var totalColetadoTipo = await _coletaRepository.SomarColetadoPorPontoETipoAsync(
                    ponto.Id, tipoResiduo.Id, cancellationToken);
                var saldoTipo = Math.Round(totalDepositadoTipo - totalColetadoTipo, 2);

                if (saldoTipo <= 0m || quantidadeColetar > saldoTipo)
                {
                    throw new ConflictException(
                        $"Saldo insuficiente de '{tipoResiduo.Nome}' em '{ponto.Nome}'. Saldo específico disponível: {Math.Max(0m, saldoTipo):F2} kg; solicitado: {quantidadeColetar:F2} kg.");
                }

                var agoraUtc = DateTime.UtcNow;

                var coleta = new ColetaResiduo
                {
                    PontoColetaId = ponto.Id,
                    TipoResiduoId = tipoResiduo.Id,
                    QuantidadeColetadaKg = quantidadeColetar,
                    DataHoraColetaUtc = agoraUtc,
                    DestinacaoFinal = request.DestinacaoFinal.Trim(),
                    ResponsavelColeta = request.ResponsavelColeta.Trim(),
                    Observacoes = string.IsNullOrWhiteSpace(request.Observacoes) ? null : request.Observacoes.Trim()
                };

                _coletaRepository.Adicionar(coleta);
                ponto.QuantidadeArmazenadaKg = Math.Round(ponto.QuantidadeArmazenadaKg - quantidadeColetar, 2);

                var ocupacao = Math.Round((ponto.QuantidadeArmazenadaKg / ponto.CapacidadeMaximaKg) * 100m, 2);
                if (ponto.Status == StatusPontoColeta.Lotado && ocupacao < 100m)
                {
                    ponto.Status = StatusPontoColeta.Ativo;
                }

                // RN05 — Resolver automaticamente apenas alertas de capacidade quando ocupação < 80%
                var alertasResolvidos = new List<AlertaAmbiental>();
                if (ocupacao < 80m)
                {
                    var alertasCapacidade = await _alertaRepository.ListarAlertasCapacidadeAtivosPorPontoAsync(
                        ponto.Id, cancellationToken);

                    foreach (var alerta in alertasCapacidade)
                    {
                        alerta.Status = StatusAlerta.Resolvido;
                        alerta.DataResolucaoUtc = agoraUtc;
                        alertasResolvidos.Add(alerta);
                    }
                }

                await _context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                _logger.LogInformation(
                    "Coleta registrada: coletaId={ColetaId} pontoColetaId={PontoColetaId} tipoResiduoId={TipoResiduoId} quantidadeKg={QuantidadeKg} alertasAutoResolvidos={AlertasCount} userId={UserId} role={Role} traceId={TraceId} timestampUtc={TimestampUtc}",
                    coleta.Id,
                    ponto.Id,
                    tipoResiduo.Id,
                    coleta.QuantidadeColetadaKg,
                    alertasResolvidos.Count,
                    _currentUser.UserId,
                    _currentUser.Role,
                    _currentUser.TraceId,
                    agoraUtc);

                return new ColetaRegistradaViewModel
                {
                    Id = coleta.Id,
                    Coleta = new ColetaResiduoViewModel
                    {
                        Id = coleta.Id,
                        PontoColetaId = ponto.Id,
                        PontoColetaNome = ponto.Nome,
                        TipoResiduoId = tipoResiduo.Id,
                        TipoResiduoNome = tipoResiduo.Nome,
                        QuantidadeColetadaKg = coleta.QuantidadeColetadaKg,
                        DataHoraColetaUtc = coleta.DataHoraColetaUtc,
                        DestinacaoFinal = coleta.DestinacaoFinal,
                        ResponsavelColeta = coleta.ResponsavelColeta,
                        Observacoes = coleta.Observacoes
                    },
                    PontoColetaAtualizado = new PontoColetaViewModel
                    {
                        Id = ponto.Id,
                        Nome = ponto.Nome,
                        Endereco = ponto.Endereco,
                        CapacidadeMaximaKg = ponto.CapacidadeMaximaKg,
                        QuantidadeArmazenadaKg = ponto.QuantidadeArmazenadaKg,
                        Status = ponto.Status.ToString(),
                        DataCadastroUtc = ponto.DataCadastroUtc
                    },
                    SaldoRestanteTipoResiduoKg = Math.Round(saldoTipo - quantidadeColetar, 2),
                    AlertasResolvidosAutomaticamente = alertasResolvidos.Select(a => new AlertaAmbientalViewModel
                    {
                        Id = a.Id,
                        PontoColetaId = ponto.Id,
                        PontoColetaNome = ponto.Nome,
                        DepositoResiduoId = a.DepositoResiduoId,
                        TipoAlerta = a.TipoAlerta,
                        Mensagem = a.Mensagem,
                        NivelSeveridade = a.NivelSeveridade.ToString(),
                        Status = a.Status.ToString(),
                        DataCriacaoUtc = a.DataCriacaoUtc,
                        DataResolucaoUtc = a.DataResolucaoUtc
                    }).ToList()
                };
            }
            catch (DbUpdateConcurrencyException)
            {
                await transaction.RollbackAsync(cancellationToken);
                _logger.LogWarning(
                    "Conflito de concorrência ao registrar coleta: pontoColetaId={PontoColetaId} userId={UserId} role={Role} traceId={TraceId} timestampUtc={TimestampUtc}",
                    request.PontoColetaId,
                    _currentUser.UserId,
                    _currentUser.Role,
                    _currentUser.TraceId,
                    DateTime.UtcNow);
                throw new ConflictException(
                    "Conflito de concorrência detectado ao atualizar o ponto de coleta. Nenhuma alteração foi persistida; tente novamente.");
            }
            catch (DbUpdateException)
            {
                await transaction.RollbackAsync(cancellationToken);
                throw new ConflictException(
                    "Não foi possível concluir a coleta devido a conflito de integridade ou atualização simultânea. Tente novamente.");
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        });
    }
}
