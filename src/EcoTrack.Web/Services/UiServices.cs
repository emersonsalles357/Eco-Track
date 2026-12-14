using System.Globalization;
using EcoTrack.Web.Interfaces;
using EcoTrack.Web.Models;
using Microsoft.JSInterop;

namespace EcoTrack.Web.Services;

public sealed class ToastService : IToastService
{
    private readonly List<ToastMessage> _messages = new();
    public IReadOnlyList<ToastMessage> Messages => _messages;
    public event Action? Changed;

    public void ShowSuccess(string title, string message) => Add(ToastSeverity.Success, title, message);
    public void ShowWarning(string title, string message) => Add(ToastSeverity.Warning, title, message);
    public void ShowError(string title, string message) => Add(ToastSeverity.Error, title, message);
    public void ShowInfo(string title, string message) => Add(ToastSeverity.Info, title, message);

    public void Dismiss(Guid id)
    {
        var removed = _messages.RemoveAll(m => m.Id == id);
        if (removed > 0)
        {
            Changed?.Invoke();
        }
    }

    private void Add(ToastSeverity severity, string title, string message)
    {
        var toast = new ToastMessage
        {
            Severity = severity,
            Title = title,
            Message = message
        };

        _messages.Add(toast);
        if (_messages.Count > 4)
        {
            _messages.RemoveAt(0);
        }

        Changed?.Invoke();
        _ = AutoDismissAsync(toast.Id, severity == ToastSeverity.Error ? 7000 : 4800);
    }

    private async Task AutoDismissAsync(Guid id, int delayMs)
    {
        await Task.Delay(delayMs);
        Dismiss(id);
    }
}

public sealed class ThemeService : IThemeService
{
    private readonly IJSRuntime _jsRuntime;

    public string CurrentTheme { get; private set; } = "light";
    public bool IsDark => CurrentTheme == "dark";
    public event Action? ThemeChanged;

    public ThemeService(IJSRuntime jsRuntime)
    {
        _jsRuntime = jsRuntime;
    }

    public async Task InitializeAsync()
    {
        try
        {
            var theme = await _jsRuntime.InvokeAsync<string>("ecoTrack.getTheme");
            CurrentTheme = theme == "dark" ? "dark" : "light";
            ThemeChanged?.Invoke();
        }
        catch (JSException)
        {
            CurrentTheme = "light";
        }
    }

    public async Task ToggleAsync()
    {
        var target = IsDark ? "light" : "dark";
        try
        {
            CurrentTheme = await _jsRuntime.InvokeAsync<string>("ecoTrack.setTheme", target);
        }
        catch (JSException)
        {
            CurrentTheme = target;
        }

        ThemeChanged?.Invoke();
    }
}

public sealed class ChartJsInteropService : IChartJsInteropService
{
    private readonly IJSRuntime _jsRuntime;

    public ChartJsInteropService(IJSRuntime jsRuntime)
    {
        _jsRuntime = jsRuntime;
    }

    public async Task RenderChartAsync(string canvasId, object config, string? unit = null)
    {
        try
        {
            await _jsRuntime.InvokeAsync<bool>("ecoTrack.renderChart", canvasId, config, unit);
        }
        catch (JSException)
        {
            // Ignora quando canvas já foi desmontado durante navegação rápida
        }
    }

    public async Task DestroyChartAsync(string canvasId)
    {
        try
        {
            await _jsRuntime.InvokeVoidAsync("ecoTrack.destroyChart", canvasId);
        }
        catch (JSException)
        {
            // Ignora em descarte fora do ciclo ativo
        }
    }
}

public static class FormattingHelper
{
    public static readonly CultureInfo PtBr = new("pt-BR");

    public static string Kg(decimal value) => $"{value.ToString("N2", PtBr)} kg";

    public static string Percent(decimal value) => $"{value.ToString("N2", PtBr)}%";

    public static string Integer(int value) => value.ToString("N0", PtBr);

    public static string DateTimeLocal(DateTime utcDateTime)
    {
        var utc = DateTime.SpecifyKind(utcDateTime, DateTimeKind.Utc);
        return utc.ToLocalTime().ToString("dd/MM/yyyy HH:mm", PtBr);
    }

    public static string DateLocal(DateTime utcDateTime)
    {
        var utc = DateTime.SpecifyKind(utcDateTime, DateTimeKind.Utc);
        return utc.ToLocalTime().ToString("dd/MM/yyyy", PtBr);
    }

    public static string UserInitials(string? nome)
    {
        if (string.IsNullOrWhiteSpace(nome)) return "ET";
        var parts = nome.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 1) return parts[0][..Math.Min(2, parts[0].Length)].ToUpperInvariant();
        return $"{parts[0][0]}{parts[^1][0]}".ToUpperInvariant();
    }

    public static string FriendlyAlertType(string tipoAlerta) => tipoAlerta switch
    {
        "CapacidadeAlta" => "Capacidade Alta",
        "CapacidadeCritica" => "Capacidade Crítica",
        "ResiduoPerigoso" => "Resíduo Perigoso",
        _ => tipoAlerta
    };

    public static string FriendlyAlertStatus(string status) => status switch
    {
        "Aberto" => "Aberto",
        "EmAnalise" => "Em Análise",
        "Resolvido" => "Resolvido",
        _ => status
    };

    public static string FriendlyPointStatus(string status) => status switch
    {
        "Ativo" => "Ativo",
        "Inativo" => "Inativo",
        "Manutencao" => "Manutenção",
        "Lotado" => "Lotado",
        _ => status
    };

    public static string FriendlySeverity(string severidade) => severidade switch
    {
        "Critica" => "Crítica",
        "Alta" => "Alta",
        "Media" => "Média",
        "Baixa" => "Baixa",
        _ => severidade
    };
}
