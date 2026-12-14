using System.Security.Claims;
using EcoTrack.Web.Interfaces;
using Microsoft.AspNetCore.Components.Authorization;

namespace EcoTrack.Web.Security;

public sealed class EcoTrackAuthStateProvider : AuthenticationStateProvider, IDisposable
{
    private static readonly ClaimsPrincipal AnonymousPrincipal = new(new ClaimsIdentity());
    private readonly ISessionStore _sessionStore;

    public EcoTrackAuthStateProvider(ISessionStore sessionStore)
    {
        _sessionStore = sessionStore;
        _sessionStore.SessionChanged += HandleSessionChanged;
    }

    public override Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        var session = _sessionStore.CurrentSession;
        if (session is null || string.IsNullOrWhiteSpace(session.AccessToken))
        {
            return Task.FromResult(new AuthenticationState(AnonymousPrincipal));
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, session.Usuario.Id.ToString()),
            new("sub", session.Usuario.Id.ToString()),
            new(ClaimTypes.Name, session.Usuario.Nome),
            new(ClaimTypes.Email, session.Usuario.Email),
            new(ClaimTypes.Role, session.Usuario.PerfilAcesso),
            new("role", session.Usuario.PerfilAcesso)
        };

        var identity = new ClaimsIdentity(claims, authenticationType: "EcoTrackJwt", nameType: ClaimTypes.Name, roleType: ClaimTypes.Role);
        return Task.FromResult(new AuthenticationState(new ClaimsPrincipal(identity)));
    }

    private void HandleSessionChanged()
    {
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }

    public void Dispose()
    {
        _sessionStore.SessionChanged -= HandleSessionChanged;
    }
}
