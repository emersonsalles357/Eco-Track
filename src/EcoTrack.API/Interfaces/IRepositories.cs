using EcoTrack.API.Models;
using EcoTrack.API.ViewModels;

namespace EcoTrack.API.Interfaces;

public interface IPontoColetaRepository
{
    Task<PagedResultViewModel<PontoColetaViewModel>> ListarPaginadoAsync(
        PontoColetaFiltroViewModel filtro,
        CancellationToken cancellationToken);

    Task<PontoColeta?> ObterPorIdParaAtualizacaoAsync(int id, CancellationToken cancellationToken);
    Task<bool> ExisteAsync(int id, CancellationToken cancellationToken);
}

public interface ITipoResiduoRepository
{
    Task<PagedResultViewModel<TipoResiduoViewModel>> ListarPaginadoAsync(
        TipoResiduoFiltroViewModel filtro,
        CancellationToken cancellationToken);

    Task<TipoResiduo?> ObterPorIdAsync(int id, CancellationToken cancellationToken);
}

public interface IDepositoRepository
{
    Task<PagedResultViewModel<DepositoResiduoViewModel>> ListarPaginadoAsync(
        DepositoFiltroViewModel filtro,
        CancellationToken cancellationToken);

    Task<decimal> SomarDepositadoPorPontoETipoAsync(
        int pontoColetaId,
        int tipoResiduoId,
        CancellationToken cancellationToken);

    Task<decimal> SomarDepositadoPerigosoPorPontoAsync(
        int pontoColetaId,
        CancellationToken cancellationToken);

    void Adicionar(DepositoResiduo deposito);
}

public interface IColetaRepository
{
    Task<PagedResultViewModel<ColetaResiduoViewModel>> ListarPaginadoAsync(
        ColetaFiltroViewModel filtro,
        CancellationToken cancellationToken);

    Task<decimal> SomarColetadoPorPontoETipoAsync(
        int pontoColetaId,
        int tipoResiduoId,
        CancellationToken cancellationToken);

    Task<decimal> SomarColetadoPerigosoPorPontoAsync(
        int pontoColetaId,
        CancellationToken cancellationToken);

    void Adicionar(ColetaResiduo coleta);
}

public interface IAlertaRepository
{
    Task<PagedResultViewModel<AlertaAmbientalViewModel>> ListarPaginadoAsync(
        AlertaFiltroViewModel filtro,
        CancellationToken cancellationToken);

    Task<AlertaAmbiental?> ObterPorIdComDetalhesParaAtualizacaoAsync(
        int id,
        CancellationToken cancellationToken);

    Task<AlertaAmbiental?> ObterAlertaCapacidadeAtivoPorPontoAsync(
        int pontoColetaId,
        CancellationToken cancellationToken);

    Task<List<AlertaAmbiental>> ListarAlertasCapacidadeAtivosPorPontoAsync(
        int pontoColetaId,
        CancellationToken cancellationToken);

    void Adicionar(AlertaAmbiental alerta);
}

public interface IIndicadoresRepository
{
    Task<IndicadoresEsgViewModel> CalcularIndicadoresAsync(
        IndicadoresFiltroViewModel filtro,
        CancellationToken cancellationToken);
}

public interface IUsuarioRepository
{
    Task<Usuario?> ObterPorEmailNormalizadoParaAtualizacaoAsync(
        string emailNormalizado,
        CancellationToken cancellationToken);
}
