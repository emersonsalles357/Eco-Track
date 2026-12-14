using System.Text.RegularExpressions;

namespace EcoTrack.API.Middlewares;

public sealed partial class RequestCorrelationMiddleware
{
    public const string CorrelationIdHeader = "X-Correlation-Id";

    private readonly RequestDelegate _next;

    public RequestCorrelationMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = ResolveCorrelationId(context);
        context.TraceIdentifier = correlationId;

        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;
            headers[CorrelationIdHeader] = correlationId;
            headers["X-Content-Type-Options"] = "nosniff";
            headers["X-Frame-Options"] = "DENY";
            headers["Referrer-Policy"] = "no-referrer";
            headers["X-Permitted-Cross-Domain-Policies"] = "none";
            headers["Permissions-Policy"] = "geolocation=(), microphone=(), camera=()";

            if (context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase))
            {
                headers["Cache-Control"] = "no-store";
                headers["Pragma"] = "no-cache";
            }

            return Task.CompletedTask;
        });

        await _next(context);
    }

    private static string ResolveCorrelationId(HttpContext context)
    {
        if (context.Request.Headers.TryGetValue(CorrelationIdHeader, out var headerValues))
        {
            var candidate = headerValues.ToString().Trim();
            if (candidate.Length is >= 8 and <= 64 && SafeCorrelationIdRegex().IsMatch(candidate))
            {
                return candidate;
            }
        }

        return string.IsNullOrWhiteSpace(context.TraceIdentifier)
            ? Guid.NewGuid().ToString("N")
            : context.TraceIdentifier;
    }

    [GeneratedRegex("^[a-zA-Z0-9._:-]+$")]
    private static partial Regex SafeCorrelationIdRegex();
}
