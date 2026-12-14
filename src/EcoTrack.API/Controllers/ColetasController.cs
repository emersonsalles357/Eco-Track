using EcoTrack.API.Interfaces;
using EcoTrack.API.Security;
using EcoTrack.API.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EcoTrack.API.Controllers;

[ApiController]
[Route("api/coletas")]
[Produces("application/json")]
[Authorize(Policy = EcoTrackPolicies.OperacaoEsg)]
public class ColetasController : ControllerBase
{
    private readonly IColetaService _service;

    public ColetasController(IColetaService service)
    {
        _service = service;
    }

    /// <summary>
    /// Lista o histórico paginado de coletas/retiradas de resíduos com filtros por ponto, tipo, período e destinação final.
    /// </summary>
    /// <remarks>Perfis autorizados: Admin e Operador.</remarks>
    /// <param name="filtro">Parâmetros de paginação e filtros de consulta.</param>
    /// <param name="cancellationToken">Token de cancelamento da requisição.</param>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResultViewModel<ColetaResiduoViewModel>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResultViewModel<ColetaResiduoViewModel>>> Listar(
        [FromQuery] ColetaFiltroViewModel filtro,
        CancellationToken cancellationToken)
    {
        var resultado = await _service.ListarColetasAsync(filtro, cancellationToken);
        return Ok(resultado);
    }

    /// <summary>
    /// Registra uma coleta/retirada de resíduos validando o saldo total e o saldo específico por tipo de resíduo.
    /// </summary>
    /// <remarks>
    /// Perfis autorizados: Admin e Operador.
    /// Rejeita retiradas superiores ao saldo específico do tipo de resíduo no ponto (HTTP 409). Resolve automaticamente alertas de capacidade se a ocupação cair abaixo de 80%, preservando alertas de resíduos perigosos.
    /// </remarks>
    /// <param name="request">Dados da coleta/retirada a ser registrada.</param>
    /// <param name="cancellationToken">Token de cancelamento da requisição.</param>
    [HttpPost]
    [ProducesResponseType(typeof(ColetaRegistradaViewModel), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ColetaRegistradaViewModel>> Registrar(
        [FromBody] RegistrarColetaViewModel request,
        CancellationToken cancellationToken)
    {
        var resultado = await _service.RegistrarColetaAsync(request, cancellationToken);
        return Created($"/api/coletas?pontoColetaId={resultado.Coleta.PontoColetaId}", resultado);
    }
}
