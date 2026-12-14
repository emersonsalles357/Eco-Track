using EcoTrack.API.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EcoTrack.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[AllowAnonymous]
public class StatusController : ControllerBase
{
    private readonly IHostEnvironment _environment;

    public StatusController(IHostEnvironment environment)
    {
        _environment = environment;
    }

    /// <summary>
    /// Retorna informações operacionais mínimas da API sem exposição de detalhes internos sensíveis.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiStatusViewModel), StatusCodes.Status200OK)]
    public ActionResult<ApiStatusViewModel> GetStatus()
    {
        var viewModel = new ApiStatusViewModel
        {
            Environment = _environment.IsDevelopment() ? _environment.EnvironmentName : "Restricted",
            ServerTimeUtc = DateTime.UtcNow
        };

        return Ok(viewModel);
    }
}
