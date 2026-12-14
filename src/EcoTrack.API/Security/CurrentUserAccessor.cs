using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace EcoTrack.API.Security;

public interface ICurrentUserAccessor
{
    string UserId { get; }
    string Role { get; }
    string TraceId { get; }
}

public sealed class CurrentUserAccessor : ICurrentUserAccessor
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserAccessor(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public string UserId =>
        _httpContextAccessor.HttpContext?.User?.FindFirstValue(JwtRegisteredClaimNames.Sub)
        ?? _httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? "anonymous";

    public string Role =>
        _httpContextAccessor.HttpContext?.User?.FindFirstValue("role")
        ?? _httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.Role)
        ?? "none";

    public string TraceId =>
        _httpContextAccessor.HttpContext?.TraceIdentifier ?? "no-http-context";
}
