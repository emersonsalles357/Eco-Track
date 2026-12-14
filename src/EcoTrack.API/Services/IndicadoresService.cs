using EcoTrack.API.Interfaces;
using EcoTrack.API.Models.Exceptions;
using EcoTrack.API.ViewModels;

namespace EcoTrack.API.Services;

public class IndicadoresService : IIndicadoresService
{
    private readonly IIndicadoresRepository _indicadoresRepository;
    private readonly IPontoColetaRepository _pontoRepository;

    public IndicadoresService(
        IIndicadoresRepository indicadoresRepository,
        IPontoColetaRepository pontoRepository)
    {
        _indicadoresRepository = indicadoresRepository;
        _pontoRepository = pontoRepository;
    }

    public async Task<IndicadoresEsgViewModel> ObterIndicadoresAsync(
        IndicadoresFiltroViewModel filtro,
        CancellationToken cancellationToken)
    {
        PeriodoConsultaValidator.Validar(filtro.DataInicioUtc, filtro.DataFimUtc);

        if (filtro.PontoColetaId.HasValue)
        {
            var existe = await _pontoRepository.ExisteAsync(filtro.PontoColetaId.Value, cancellationToken);
            if (!existe)
            {
                throw new NotFoundException($"Ponto de coleta com ID {filtro.PontoColetaId.Value} não encontrado.");
            }
        }

        return await _indicadoresRepository.CalcularIndicadoresAsync(filtro, cancellationToken);
    }
}
