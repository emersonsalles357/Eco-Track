using System.ComponentModel.DataAnnotations;
using EcoTrack.API.Interfaces;
using EcoTrack.API.Security;
using EcoTrack.API.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EcoTrack.API.Controllers;

[ApiController]
[Route("api/alertas")]
[Produces("application/json")]
[Authorize(Policy = EcoTrackPolicies.OperacaoEsg)]
public class AlertasController : ControllerBase
{
    private readonly IAlertaService _service;

    public AlertasController(IAlertaService service)
    {
        _service = service;
    }

    /// <summary>
    /// Lista alertas ambientais de forma paginada, ordenados por severidade (Crítica &gt; Alta &gt; Média &gt; Baixa) e data de criação.
    /// </summary>
    /// <remarks>Perfis autorizados: Admin e Operador.</remarks>
    /// <param name="filtro">Parâmetros de paginação e filtros por ponto, severidade, tipo e status.</param>
    /// <param name="cancellationToken">Token de cancelamento da requisição.</param>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResultViewModel<AlertaAmbientalViewModel>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResultViewModel<AlertaAmbientalViewModel>>> Listar(
        [FromQuery] AlertaFiltroViewModel filtro,
        CancellationToken cancellationToken)
    {
        var resultado = await _service.ListarAlertasAsync(filtro, cancellationToken);
        return Ok(resultado);
    }

    /// <summary>
    /// Resolve um alerta ambiental após validar se a condição ambiental permite encerramento (operação idempotente, exclusiva Admin).
    /// </summary>
    /// <remarks>
    /// Perfil autorizado: exclusivamente Admin.
    /// Alertas de capacidade exigem ocupação atual &lt; 80%. Alertas de resíduo perigoso exigem saldo zero do material perigoso no ponto. Requisições repetidas em alertas já resolvidos retornam HTTP 200 preservando a data original de resolução.
    /// </remarks>
    /// <param name="id">Identificador positivo do alerta ambiental.</param>
    /// <param name="cancellationToken">Token de cancelamento da requisição.</param>
    [HttpPatch("{id:int}/resolver")]
    [Authorize(Policy = EcoTrackPolicies.SomenteAdmin)]
    [ProducesResponseType(typeof(ResolverAlertaResultadoViewModel), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ResolverAlertaResultadoViewModel>> Resolver(
        [FromRoute, Range(1, int.MaxValue, ErrorMessage = "O identificador do alerta deve ser positivo.")] int id,
        CancellationToken cancellationToken)
    {
        var resultado = await _service.ResolverAlertaAsync(id, cancellationToken);
        return Ok(resultado);
    }
}
