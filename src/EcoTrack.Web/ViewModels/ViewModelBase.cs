using EcoTrack.Web.Models;

namespace EcoTrack.Web.ViewModels;

public abstract class ViewModelBase
{
    public event Action? StateChanged;

    public bool IsLoading { get; protected set; }
    public bool IsSubmitting { get; protected set; }
    public string? ErrorTitle { get; protected set; }
    public string? ErrorMessage { get; protected set; }
    public IReadOnlyList<string> ValidationErrors { get; protected set; } = Array.Empty<string>();
    public bool IsAccessDenied { get; protected set; }
    public bool IsServiceUnavailable { get; protected set; }

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    protected void NotifyStateChanged() => StateChanged?.Invoke();

    protected void ClearError()
    {
        ErrorTitle = null;
        ErrorMessage = null;
        ValidationErrors = Array.Empty<string>();
        IsAccessDenied = false;
        IsServiceUnavailable = false;
    }

    protected void ApplyError<T>(ApiResult<T> result)
    {
        ErrorTitle = result.ErrorTitle ?? "Erro na operação";
        ErrorMessage = result.ErrorMessage ?? "Não foi possível concluir a solicitação.";
        ValidationErrors = result.ValidationErrors;
        IsAccessDenied = result.IsForbidden;
        IsServiceUnavailable = result.IsServiceUnavailable;
    }
}
