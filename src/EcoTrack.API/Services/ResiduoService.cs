using System.Data;
using EcoTrack.API.Data;
using EcoTrack.API.Interfaces;
using EcoTrack.API.Models;
using EcoTrack.API.Models.Exceptions;
using EcoTrack.API.Security;
using EcoTrack.API.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace EcoTrack.API.Services;

public class ResiduoService : IResiduoService
{
    private readonly EcoTrackDbContext _context;
    private readonly IPontoColetaRepository _pontoRepository;
    private readonly ITipoResiduoRepository _tipoResiduoRepository;
    private readonly IDepositoRepository _depositoRepository;
    private readonly IAlertaRepository _alertaRepository;
    private readonly ICurrentUserAccessor _currentUser;
    private readonly ILogger<ResiduoService> _logger;

    public ResiduoService(
        EcoTrackDbContext context,
        IPontoColetaRepository pontoRepository,
        ITipoResiduoRepository tipoResiduoRepository,
        IDepositoRepository depositoRepository,
        IAlertaRepository alertaRepository,
        ICurrentUserAccessor currentUser,
        ILogger<ResiduoService> logger)
    {
        _context = context;
        _pontoRepository = pontoRepository;
        _tipoResiduoRepository = tipoResiduoRepository;
        _depositoRepository = depositoRepository;
        _alertaRepository = alertaRepository;
        _currentUser = currentUser;
        _logger = logger;
    }

    public Task<PagedResultViewModel<DepositoResiduoViewModel>> ListarDepositosAsync(
        DepositoFiltroViewModel filtro,
        CancellationToken cancellationToken)
    {
        PeriodoConsultaValidator.Validar(filtro.DataInicioUtc, filtro.DataFimUtc);
        return _depositoRepository.ListarPaginadoAsync(filtro, cancellationToken);
    }

    public async Task<DepositoRegistradoViewModel> RegistrarDepositoAsync(
        RegistrarDepositoViewModel request,
        CancellationToken cancellationToken)
    {
        if (request.QuantidadeKg <= 0m)
        {
            throw new BusinessValidationException("A quantidade depositada deve ser maior que zero.");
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

                if (ponto.Status != StatusPontoColeta.Ativo)
                {
                    throw new ConflictException(
                        $"O ponto de coleta '{ponto.Nome}' não aceita depósitos no status atual '{ponto.Status}'.");
                }

                var novaQuantidade = Math.Round(ponto.QuantidadeArmazenadaKg + request.QuantidadeKg, 2);
                if (novaQuantidade > ponto.CapacidadeMaximaKg)
                {
                    var disponivel = Math.Round(ponto.CapacidadeMaximaKg - ponto.QuantidadeArmazenadaKg, 2);
                    throw new ConflictException(
                        $"Capacidade máxima excedida para '{ponto.Nome}'. Disponível: {disponivel:F2} kg; solicitado: {request.QuantidadeKg:F2} kg.");
                }

                var agoraUtc = DateTime.UtcNow;

                var deposito = new DepositoResiduo
                {
                    PontoColetaId = ponto.Id,
                    TipoResiduoId = tipoResiduo.Id,
                    QuantidadeKg = Math.Round(request.QuantidadeKg, 2),
                    DataHoraDepositoUtc = agoraUtc,
                    Observacoes = string.IsNullOrWhiteSpace(request.Observacoes) ? null : request.Observacoes.Trim()
                };

                _depositoRepository.Adicionar(deposito);
                ponto.QuantidadeArmazenadaKg = novaQuantidade;

                var ocupacao = Math.Round((ponto.QuantidadeArmazenadaKg / ponto.CapacidadeMaximaKg) * 100m, 2);
                var alertasAfetados = new List<AlertaAmbiental>();

                // RN02 — Alerta automático de capacidade (80% Alta / 100% Crítica, sem duplicação)
                if (ocupacao >= 100m)
                {
                    ponto.Status = StatusPontoColeta.Lotado;
                    var alertaExistente = await _alertaRepository.ObterAlertaCapacidadeAtivoPorPontoAsync(ponto.Id, cancellationToken);
                    var mensagem = $"{ponto.Nome} atingiu {ocupacao:F2}% da capacidade máxima ({ponto.QuantidadeArmazenadaKg:F2} kg / {ponto.CapacidadeMaximaKg:F2} kg). Coleta urgente necessária.";

                    if (alertaExistente is not null)
                    {
                        alertaExistente.TipoAlerta = "CapacidadeCritica";
                        alertaExistente.NivelSeveridade = NivelSeveridadeAlerta.Critica;
                        alertaExistente.Mensagem = mensagem;
                        alertasAfetados.Add(alertaExistente);
                    }
                    else
                    {
                        var novoAlerta = new AlertaAmbiental
                        {
                            PontoColetaId = ponto.Id,
                            TipoAlerta = "CapacidadeCritica",
                            Mensagem = mensagem,
                            NivelSeveridade = NivelSeveridadeAlerta.Critica,
                            Status = StatusAlerta.Aberto,
                            DataCriacaoUtc = agoraUtc
                        };
                        _alertaRepository.Adicionar(novoAlerta);
                        alertasAfetados.Add(novoAlerta);
                    }
                }
                else if (ocupacao >= 80m)
                {
                    var alertaExistente = await _alertaRepository.ObterAlertaCapacidadeAtivoPorPontoAsync(ponto.Id, cancellationToken);
                    var mensagem = $"{ponto.Nome} atingiu {ocupacao:F2}% da capacidade máxima ({ponto.QuantidadeArmazenadaKg:F2} kg / {ponto.CapacidadeMaximaKg:F2} kg). Agendar coleta preventiva.";

                    if (alertaExistente is not null)
                    {
                        alertaExistente.Mensagem = mensagem;
                        alertasAfetados.Add(alertaExistente);
                    }
                    else
                    {
                        var novoAlerta = new AlertaAmbiental
                        {
                            PontoColetaId = ponto.Id,
                            TipoAlerta = "CapacidadeAlta",
                            Mensagem = mensagem,
                            NivelSeveridade = NivelSeveridadeAlerta.Alta,
                            Status = StatusAlerta.Aberto,
                            DataCriacaoUtc = agoraUtc
                        };
                        _alertaRepository.Adicionar(novoAlerta);
                        alertasAfetados.Add(novoAlerta);
                    }
                }

                // RN03 — Alerta específico e rastreável para resíduo perigoso
                if (tipoResiduo.Perigoso)
                {
                    var alertaPerigoso = new AlertaAmbiental
                    {
                        PontoColetaId = ponto.Id,
                        DepositoResiduo = deposito,
                        TipoAlerta = "ResiduoPerigoso",
                        Mensagem = $"Depósito de {deposito.QuantidadeKg:F2} kg de resíduo perigoso ({tipoResiduo.Nome}) em {ponto.Nome}. Orientação: {tipoResiduo.OrientacaoDescarte}",
                        NivelSeveridade = NivelSeveridadeAlerta.Alta,
                        Status = StatusAlerta.Aberto,
                        DataCriacaoUtc = agoraUtc
                    };
                    _alertaRepository.Adicionar(alertaPerigoso);
                    alertasAfetados.Add(alertaPerigoso);
                }

                await _context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                _logger.LogInformation(
                    "Depósito registrado: depositoId={DepositoId} pontoColetaId={PontoColetaId} tipoResiduoId={TipoResiduoId} quantidadeKg={QuantidadeKg} alertasAfetados={AlertasCount} userId={UserId} role={Role} traceId={TraceId} timestampUtc={TimestampUtc}",
                    deposito.Id,
                    ponto.Id,
                    tipoResiduo.Id,
                    deposito.QuantidadeKg,
                    alertasAfetados.Count,
                    _currentUser.UserId,
                    _currentUser.Role,
                    _currentUser.TraceId,
                    agoraUtc);

                return new DepositoRegistradoViewModel
                {
                    Id = deposito.Id,
                    Deposito = new DepositoResiduoViewModel
                    {
                        Id = deposito.Id,
                        PontoColetaId = ponto.Id,
                        PontoColetaNome = ponto.Nome,
                        TipoResiduoId = tipoResiduo.Id,
                        TipoResiduoNome = tipoResiduo.Nome,
                        Categoria = tipoResiduo.Categoria,
                        Reciclavel = tipoResiduo.Reciclavel,
                        Perigoso = tipoResiduo.Perigoso,
                        QuantidadeKg = deposito.QuantidadeKg,
                        DataHoraDepositoUtc = deposito.DataHoraDepositoUtc,
                        Observacoes = deposito.Observacoes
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
                    AlertasGeradosOuAtualizados = alertasAfetados.Select(a => new AlertaAmbientalViewModel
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
                    "Conflito de concorrência ao registrar depósito: pontoColetaId={PontoColetaId} userId={UserId} role={Role} traceId={TraceId} timestampUtc={TimestampUtc}",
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
                    "Não foi possível concluir o depósito devido a conflito de integridade ou atualização simultânea. Tente novamente.");
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        });
    }
}
