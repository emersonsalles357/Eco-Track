using EcoTrack.API.Interfaces;
using EcoTrack.API.Security;
using EcoTrack.API.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EcoTrack.API.Controllers;

[ApiController]
[Route("api/residuos")]
[Produces("application/json")]
[Authorize(Policy = EcoTrackPolicies.OperacaoEsg)]
public class ResiduosController : ControllerBase
{
    private readonly IResiduoService _service;

    public ResiduosController(IResiduoService service)
    {
        _service = service;
    }

    /// <summary>
    /// Lista o histórico paginado de depósitos de resíduos com filtros por ponto, tipo, período e classificação ambiental.
    /// </summary>
    /// <remarks>Perfis autorizados: Admin e Operador.</remarks>
    /// <param name="filtro">Parâmetros de paginação e filtros de consulta.</param>
    /// <param name="cancellationToken">Token de cancelamento da requisição.</param>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResultViewModel<DepositoResiduoViewModel>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResultViewModel<DepositoResiduoViewModel>>> Listar(
        [FromQuery] DepositoFiltroViewModel filtro,
        CancellationToken cancellationToken)
    {
        var resultado = await _service.ListarDepositosAsync(filtro, cancellationToken);
        return Ok(resultado);
    }

    /// <summary>
    /// Registra um novo depósito de resíduo de forma atômica, atualizando o saldo do ponto e disparando alertas automáticos.
    /// </summary>
    /// <remarks>
    /// Perfis autorizados: Admin e Operador.
    /// Rejeita depósitos que excedam a capacidade máxima (HTTP 409). Gera alerta automático aos 80% (Alta), eleva para Crítica aos 100% e gera alerta rastreável para resíduos perigosos.
    /// </remarks>
    /// <param name="request">Dados do depósito de resíduo a ser registrado.</param>
    /// <param name="cancellationToken">Token de cancelamento da requisição.</param>
    [HttpPost]
    [ProducesResponseType(typeof(DepositoRegistradoViewModel), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DepositoRegistradoViewModel>> Registrar(
        [FromBody] RegistrarDepositoViewModel request,
        CancellationToken cancellationToken)
    {
        var resultado = await _service.RegistrarDepositoAsync(request, cancellationToken);
        return Created($"/api/residuos?pontoColetaId={resultado.Deposito.PontoColetaId}", resultado);
    }
}
