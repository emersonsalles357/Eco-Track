using EcoTrack.API.Interfaces;
using EcoTrack.API.Security;
using EcoTrack.API.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EcoTrack.API.Controllers;

[ApiController]
[Route("api/indicadores")]
[Produces("application/json")]
[Authorize(Policy = EcoTrackPolicies.OperacaoEsg)]
public class IndicadoresController : ControllerBase
{
    private readonly IIndicadoresService _service;

    public IndicadoresController(IIndicadoresService service)
    {
        _service = service;
    }

    /// <summary>
    /// Retorna indicadores ambientais ESG agregados no SQL Server, separando estoque atual e movimentação no período.
    /// </summary>
    /// <remarks>
    /// Perfis autorizados: Admin e Operador.
    /// Distingue materiais potencialmente recicláveis daqueles efetivamente encaminhados à reciclagem/logística reversa nas coletas realizadas, tratando divisões por zero.
    /// </remarks>
    /// <param name="filtro">Filtros opcionais por ponto de coleta e período UTC (dataInicioUtc, dataFimUtc).</param>
    /// <param name="cancellationToken">Token de cancelamento da requisição.</param>
    [HttpGet]
    [ProducesResponseType(typeof(IndicadoresEsgViewModel), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IndicadoresEsgViewModel>> Obter(
        [FromQuery] IndicadoresFiltroViewModel filtro,
        CancellationToken cancellationToken)
    {
        var resultado = await _service.ObterIndicadoresAsync(filtro, cancellationToken);
        return Ok(resultado);
    }
}
