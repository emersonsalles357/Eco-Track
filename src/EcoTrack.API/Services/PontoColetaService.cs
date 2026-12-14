using EcoTrack.API.Interfaces;
using EcoTrack.API.ViewModels;

namespace EcoTrack.API.Services;

public class PontoColetaService : IPontoColetaService
{
    private readonly IPontoColetaRepository _repository;

    public PontoColetaService(IPontoColetaRepository repository)
    {
        _repository = repository;
    }

    public Task<PagedResultViewModel<PontoColetaViewModel>> ListarAsync(
        PontoColetaFiltroViewModel filtro,
        CancellationToken cancellationToken)
    {
        return _repository.ListarPaginadoAsync(filtro, cancellationToken);
    }
}
