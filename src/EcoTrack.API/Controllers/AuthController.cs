using EcoTrack.API.Interfaces;
using EcoTrack.API.Security;
using EcoTrack.API.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace EcoTrack.API.Controllers;

[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    /// <summary>
    /// Autentica um usuário cadastrado e emite um token JWT Bearer válido por 30 minutos.
    /// </summary>
    /// <remarks>
    /// Protegido por Rate Limiting (padrão: 5 requisições por minuto por origem).
    /// Credenciais inválidas ou usuário inativo retornam HTTP 401 com mensagem genérica.
    /// </remarks>
    /// <param name="request">E-mail e senha do usuário.</param>
    /// <param name="cancellationToken">Token de cancelamento da requisição.</param>
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Login)]
    [ProducesResponseType(typeof(LoginResponseViewModel), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<LoginResponseViewModel>> Login(
        [FromBody] LoginRequestViewModel request,
        CancellationToken cancellationToken)
    {
        var resultado = await _authService.AutenticarAsync(request, cancellationToken);
        return Ok(resultado);
    }
}
