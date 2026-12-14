using EcoTrack.Web.Interfaces;
using EcoTrack.Web.Models;
using Microsoft.AspNetCore.Components;

namespace EcoTrack.Web.ViewModels;

public sealed class LoginViewModel : ViewModelBase, IDisposable
{
    private readonly IAuthApiService _authApiService;
    private readonly ISessionStore _sessionStore;
    private readonly NavigationManager _navigationManager;

    private CancellationTokenSource? _cooldownCts;

    public LoginRequestModel Form { get; } = new();
    public bool ShowPassword { get; private set; }
    public string? SessionNotice { get; private set; }
    public int RetryAfterRemainingSeconds { get; private set; }
    public bool IsRateLimited => RetryAfterRemainingSeconds > 0;

    public LoginViewModel(
        IAuthApiService authApiService,
        ISessionStore sessionStore,
        NavigationManager navigationManager)
    {
        _authApiService = authApiService;
        _sessionStore = sessionStore;
        _navigationManager = navigationManager;
    }

    public void Initialize()
    {
        if (_sessionStore.IsAuthenticated)
        {
            _navigationManager.NavigateTo("/dashboard", replace: true);
            return;
        }

        SessionNotice = _sessionStore.ConsumeSessionNotice();
        ClearError();
        NotifyStateChanged();
    }

    public void TogglePasswordVisibility()
    {
        ShowPassword = !ShowPassword;
        NotifyStateChanged();
    }

    public async Task SubmitAsync()
    {
        if (IsSubmitting || IsRateLimited)
        {
            return;
        }

        ClearError();
        SessionNotice = null;
        IsSubmitting = true;
        NotifyStateChanged();

        try
        {
            var payload = new LoginRequestModel
            {
                Email = Form.Email.Trim(),
                Senha = Form.Senha
            };

            var result = await _authApiService.LoginAsync(payload);

            if (result.IsSuccess && result.Data is not null)
            {
                Form.Senha = string.Empty;
                _sessionStore.SetSession(result.Data);
                _navigationManager.NavigateTo("/dashboard", replace: true);
                return;
            }

            if (result.IsUnauthorized)
            {
                ErrorTitle = "Credenciais inválidas";
                ErrorMessage = "E-mail ou senha incorretos, ou usuário inativo. Verifique seus dados e tente novamente.";
            }
            else if (result.IsTooManyRequests)
            {
                var waitSeconds = result.RetryAfterSeconds ?? 60;
                ErrorTitle = "Muitas tentativas de acesso";
                ErrorMessage = $"Por segurança, novas tentativas estão temporariamente bloqueadas. Aguarde {waitSeconds} segundo(s).";
                StartCooldown(waitSeconds);
            }
            else
            {
                ApplyError(result);
            }
        }
        finally
        {
            IsSubmitting = false;
            NotifyStateChanged();
        }
    }

    private void StartCooldown(int seconds)
    {
        _cooldownCts?.Cancel();
        _cooldownCts?.Dispose();
        _cooldownCts = new CancellationTokenSource();
        RetryAfterRemainingSeconds = Math.Max(1, seconds);
        _ = RunCooldownLoopAsync(_cooldownCts.Token);
    }

    private async Task RunCooldownLoopAsync(CancellationToken token)
    {
        try
        {
            while (RetryAfterRemainingSeconds > 0 && !token.IsCancellationRequested)
            {
                await Task.Delay(1000, token);
                RetryAfterRemainingSeconds = Math.Max(0, RetryAfterRemainingSeconds - 1);
                if (RetryAfterRemainingSeconds > 0)
                {
                    ErrorMessage = $"Por segurança, novas tentativas estão temporariamente bloqueadas. Aguarde {RetryAfterRemainingSeconds} segundo(s).";
                }
                else
                {
                    ClearError();
                }

                NotifyStateChanged();
            }
        }
        catch (TaskCanceledException)
        {
            // Cancelado no descarte ou nova tentativa
        }
    }

    public void Dispose()
    {
        _cooldownCts?.Cancel();
        _cooldownCts?.Dispose();
    }
}
