using System.Net;

namespace EcoTrack.Web.Models;

public sealed class ApiProblemDetails
{
    public string? Type { get; set; }
    public string? Title { get; set; }
    public int? Status { get; set; }
    public string? Detail { get; set; }
    public string? Instance { get; set; }
    public string? TraceId { get; set; }
    public Dictionary<string, string[]>? Errors { get; set; }
}

public sealed class ApiResult<T>
{
    public bool IsSuccess { get; init; }
    public HttpStatusCode StatusCode { get; init; }
    public T? Data { get; init; }
    public string? ErrorTitle { get; init; }
    public string? ErrorMessage { get; init; }
    public IReadOnlyList<string> ValidationErrors { get; init; } = Array.Empty<string>();
    public int? RetryAfterSeconds { get; init; }
    public bool IsUnauthorized => StatusCode == HttpStatusCode.Unauthorized;
    public bool IsForbidden => StatusCode == HttpStatusCode.Forbidden;
    public bool IsNotFound => StatusCode == HttpStatusCode.NotFound;
    public bool IsConflict => StatusCode == HttpStatusCode.Conflict;
    public bool IsTooManyRequests => StatusCode == (HttpStatusCode)429;
    public bool IsServiceUnavailable => StatusCode == 0 || (int)StatusCode >= 500;

    public static ApiResult<T> Ok(T data, HttpStatusCode statusCode = HttpStatusCode.OK) =>
        new() { IsSuccess = true, StatusCode = statusCode, Data = data };

    public static ApiResult<T> Fail(
        HttpStatusCode statusCode,
        string title,
        string message,
        IReadOnlyList<string>? validationErrors = null,
        int? retryAfterSeconds = null) =>
        new()
        {
            IsSuccess = false,
            StatusCode = statusCode,
            ErrorTitle = title,
            ErrorMessage = message,
            ValidationErrors = validationErrors ?? Array.Empty<string>(),
            RetryAfterSeconds = retryAfterSeconds
        };
}

public sealed class PagedResultModel<T>
{
    public List<T> Items { get; set; } = new();
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public int TotalItems { get; set; }
    public int TotalPages { get; set; }
    public bool HasPreviousPage { get; set; }
    public bool HasNextPage { get; set; }
}
