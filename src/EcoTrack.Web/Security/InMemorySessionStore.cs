using EcoTrack.Web.Interfaces;
using EcoTrack.Web.Models;

namespace EcoTrack.Web.Security;

/// <summary>
/// Armazena a sessão JWT exclusivamente em memória durante o ciclo de vida da aba.
/// Não persiste tokens ou credenciais em localStorage, sessionStorage ou cookies.
/// </summary>
public sealed class InMemorySessionStore : ISessionStore
{
    private UserSession? _session;
    private string? _pendingSessionNotice;

    public event Action? SessionChanged;

    public UserSession? CurrentSession
    {
        get
        {
            if (_session is not null && _session.IsExpired)
            {
                _session = null;
                _pendingSessionNotice = "Sua sessão expirou por segurança. Faça login novamente para continuar.";
                SessionChanged?.Invoke();
            }

            return _session;
        }
    }

    public bool IsAuthenticated => CurrentSession is not null;

    public bool IsAdmin => CurrentSession?.IsAdmin ?? false;

    public string? PendingSessionNotice => _pendingSessionNotice;

    public void SetSession(LoginResponseModel response)
    {
        _session = new UserSession
        {
            AccessToken = response.AccessToken,
            ExpiresAtUtc = response.ExpiresAtUtc,
            Usuario = response.Usuario
        };
        _pendingSessionNotice = null;
        SessionChanged?.Invoke();
    }

    public void ClearSession(string? notice = null)
    {
        var hadSession = _session is not null;
        _session = null;

        if (!string.IsNullOrWhiteSpace(notice))
        {
            _pendingSessionNotice = notice;
        }

        if (hadSession || !string.IsNullOrWhiteSpace(notice))
        {
            SessionChanged?.Invoke();
        }
    }

    public string? ConsumeSessionNotice()
    {
        var notice = _pendingSessionNotice;
        _pendingSessionNotice = null;
        return notice;
    }
}
