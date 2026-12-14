using EcoTrack.API.Interfaces;
using EcoTrack.API.Security;
using EcoTrack.API.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EcoTrack.API.Controllers;

[ApiController]
[Route("api/pontos-coleta")]
[Produces("application/json")]
[Authorize(Policy = EcoTrackPolicies.OperacaoEsg)]
public class PontosColetaController : ControllerBase
{
    private readonly IPontoColetaService _service;

    public PontosColetaController(IPontoColetaService service)
    {
        _service = service;
    }

    /// <summary>
    /// Lista pontos de coleta de forma paginada com capacidade, ocupação percentual e situação operacional.
    /// </summary>
    /// <remarks>
    /// Perfis autorizados: Admin e Operador.
    /// Classificação operacional: Normal (&lt; 80%), Atenção (&gt;= 80% e &lt; 100%) e Lotado (100%).
    /// </remarks>
    /// <param name="filtro">Parâmetros de paginação (page, pageSize até 100) e filtros por nome, status e ocupação mínima.</param>
    /// <param name="cancellationToken">Token de cancelamento da requisição.</param>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResultViewModel<PontoColetaViewModel>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResultViewModel<PontoColetaViewModel>>> Listar(
        [FromQuery] PontoColetaFiltroViewModel filtro,
        CancellationToken cancellationToken)
    {
        var resultado = await _service.ListarAsync(filtro, cancellationToken);
        return Ok(resultado);
    }
}
