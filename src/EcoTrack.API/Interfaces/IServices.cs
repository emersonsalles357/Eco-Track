using EcoTrack.API.ViewModels;

namespace EcoTrack.API.Interfaces;

public interface IPontoColetaService
{
    Task<PagedResultViewModel<PontoColetaViewModel>> ListarAsync(
        PontoColetaFiltroViewModel filtro,
        CancellationToken cancellationToken);
}

public interface ITipoResiduoService
{
    Task<PagedResultViewModel<TipoResiduoViewModel>> ListarAsync(
        TipoResiduoFiltroViewModel filtro,
        CancellationToken cancellationToken);
}

public interface IResiduoService
{
    Task<PagedResultViewModel<DepositoResiduoViewModel>> ListarDepositosAsync(
        DepositoFiltroViewModel filtro,
        CancellationToken cancellationToken);

    Task<DepositoRegistradoViewModel> RegistrarDepositoAsync(
        RegistrarDepositoViewModel request,
        CancellationToken cancellationToken);
}

public interface IColetaService
{
    Task<PagedResultViewModel<ColetaResiduoViewModel>> ListarColetasAsync(
        ColetaFiltroViewModel filtro,
        CancellationToken cancellationToken);

    Task<ColetaRegistradaViewModel> RegistrarColetaAsync(
        RegistrarColetaViewModel request,
        CancellationToken cancellationToken);
}

public interface IAlertaService
{
    Task<PagedResultViewModel<AlertaAmbientalViewModel>> ListarAlertasAsync(
        AlertaFiltroViewModel filtro,
        CancellationToken cancellationToken);

    Task<ResolverAlertaResultadoViewModel> ResolverAlertaAsync(
        int id,
        CancellationToken cancellationToken);
}

public interface IIndicadoresService
{
    Task<IndicadoresEsgViewModel> ObterIndicadoresAsync(
        IndicadoresFiltroViewModel filtro,
        CancellationToken cancellationToken);
}

public interface IAuthService
{
    Task<LoginResponseViewModel> AutenticarAsync(
        LoginRequestViewModel request,
        CancellationToken cancellationToken);
}
