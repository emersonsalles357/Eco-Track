namespace EcoTrack.Web.Models;

public enum ToastSeverity
{
    Success,
    Warning,
    Error,
    Info
}

public sealed class ToastMessage
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public ToastSeverity Severity { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
}

public sealed record BreadcrumbItem(string Label, string? Href = null);

public sealed record ApiEndpointCatalogItem(
    string Method,
    string Path,
    string AccessPolicy,
    string Summary,
    string StatusCodes);
