using EcoTrack.API.Interfaces;
using EcoTrack.API.ViewModels;

namespace EcoTrack.API.Services;

public class TipoResiduoService : ITipoResiduoService
{
    private readonly ITipoResiduoRepository _repository;

    public TipoResiduoService(ITipoResiduoRepository repository)
    {
        _repository = repository;
    }

    public Task<PagedResultViewModel<TipoResiduoViewModel>> ListarAsync(
        TipoResiduoFiltroViewModel filtro,
        CancellationToken cancellationToken)
    {
        return _repository.ListarPaginadoAsync(filtro, cancellationToken);
    }
}
