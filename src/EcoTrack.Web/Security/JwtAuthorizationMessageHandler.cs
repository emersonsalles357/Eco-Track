using System.Net;
using System.Net.Http.Headers;
using EcoTrack.Web.Interfaces;
using Microsoft.AspNetCore.Components;

namespace EcoTrack.Web.Security;

/// <summary>
/// Anexa o token Bearer exclusivamente para a mesma origem configurada e trata expiração (HTTP 401).
/// </summary>
public sealed class JwtAuthorizationMessageHandler : DelegatingHandler
{
    private readonly ISessionStore _sessionStore;
    private readonly NavigationManager _navigationManager;

    public JwtAuthorizationMessageHandler(
        ISessionStore sessionStore,
        NavigationManager navigationManager)
    {
        _sessionStore = sessionStore;
        _navigationManager = navigationManager;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var isLoginRequest = request.RequestUri is not null &&
            request.RequestUri.AbsolutePath.Contains("/api/auth/login", StringComparison.OrdinalIgnoreCase);

        var isSameOrigin = IsSameOrigin(request.RequestUri);

        if (!isLoginRequest && isSameOrigin)
        {
            var session = _sessionStore.CurrentSession;
            if (session is not null && !string.IsNullOrWhiteSpace(session.AccessToken))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
            }
        }

        var response = await base.SendAsync(request, cancellationToken);

        if (!isLoginRequest && isSameOrigin && response.StatusCode == HttpStatusCode.Unauthorized)
        {
            _sessionStore.ClearSession("Sua sessão expirou ou o token não é mais válido. Faça login novamente.");
            NavigateToLoginIfNeeded();
        }

        return response;
    }

    private bool IsSameOrigin(Uri? requestUri)
    {
        if (requestUri is null)
        {
            return false;
        }

        if (!requestUri.IsAbsoluteUri)
        {
            return true;
        }

        var appOrigin = new Uri(_navigationManager.BaseUri);
        return string.Equals(requestUri.Scheme, appOrigin.Scheme, StringComparison.OrdinalIgnoreCase) &&
               string.Equals(requestUri.Host, appOrigin.Host, StringComparison.OrdinalIgnoreCase) &&
               requestUri.Port == appOrigin.Port;
    }

    private void NavigateToLoginIfNeeded()
    {
        var currentUri = _navigationManager.ToBaseRelativePath(_navigationManager.Uri);
        if (!currentUri.StartsWith("login", StringComparison.OrdinalIgnoreCase))
        {
            _navigationManager.NavigateTo("/login", replace: true);
        }
    }
}
