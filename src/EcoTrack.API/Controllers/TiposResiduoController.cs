using EcoTrack.API.Interfaces;
using EcoTrack.API.Security;
using EcoTrack.API.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EcoTrack.API.Controllers;

[ApiController]
[Route("api/tipos-residuo")]
[Produces("application/json")]
[Authorize(Policy = EcoTrackPolicies.OperacaoEsg)]
public class TiposResiduoController : ControllerBase
{
    private readonly ITipoResiduoService _service;

    public TiposResiduoController(ITipoResiduoService service)
    {
        _service = service;
    }

    /// <summary>
    /// Lista o catálogo paginado de tipos de resíduo cadastrados com classificação ambiental e orientação de descarte.
    /// </summary>
    /// <remarks>
    /// Perfis autorizados: Admin e Operador.
    /// Utilizado pela interface web e integrações externas para preencher seletores com identificadores reais do banco de dados.
    /// </remarks>
    /// <param name="filtro">Parâmetros de paginação (page, pageSize até 100) e filtros por nome, categoria, reciclável e perigoso.</param>
    /// <param name="cancellationToken">Token de cancelamento da requisição.</param>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResultViewModel<TipoResiduoViewModel>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResultViewModel<TipoResiduoViewModel>>> Listar(
        [FromQuery] TipoResiduoFiltroViewModel filtro,
        CancellationToken cancellationToken)
    {
        var resultado = await _service.ListarAsync(filtro, cancellationToken);
        return Ok(resultado);
    }
}
