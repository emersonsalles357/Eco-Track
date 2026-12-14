using System.Text.Json;
using EcoTrack.API.Models.Exceptions;
using EcoTrack.API.Security;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;

namespace EcoTrack.API.Middlewares;

public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var traceId = httpContext.TraceIdentifier;
        var path = httpContext.Request.Path.Value ?? string.Empty;

        var (statusCode, title, detail) = exception switch
        {
            DomainException domainEx => (domainEx.StatusCode, domainEx.Title, domainEx.Message),

            DbUpdateConcurrencyException => (
                StatusCodes.Status409Conflict,
                "Conflito de concorrência",
                "O registro foi modificado por outra operação simultânea. Nenhuma alteração foi persistida; tente novamente."),

            BadHttpRequestException => (
                StatusCodes.Status400BadRequest,
                "Requisição inválida",
                "O corpo ou os parâmetros da requisição são inválidos."),

            JsonException => (
                StatusCodes.Status400BadRequest,
                "Payload JSON inválido",
                "O JSON enviado está malformado ou contém propriedades não permitidas."),

            _ => (
                StatusCodes.Status500InternalServerError,
                "Erro interno no servidor",
                "Ocorreu um erro inesperado ao processar a solicitação.")
        };

        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(
                exception,
                "Erro inesperado ao processar {Method} {Path} traceId={TraceId} timestampUtc={TimestampUtc}",
                httpContext.Request.Method,
                path,
                traceId,
                DateTime.UtcNow);
        }
        else if (exception is DbUpdateConcurrencyException)
        {
            _logger.LogWarning(
                "Conflito de concorrência em {Method} {Path} traceId={TraceId} timestampUtc={TimestampUtc}",
                httpContext.Request.Method,
                path,
                traceId,
                DateTime.UtcNow);
        }
        else
        {
            _logger.LogInformation(
                "Exceção de aplicação tratada: status={StatusCode} method={Method} path={Path} traceId={TraceId}",
                statusCode,
                httpContext.Request.Method,
                path,
                traceId);
        }

        await ProblemDetailsResponseHelper.WriteAsync(
            httpContext,
            statusCode,
            title,
            detail,
            cancellationToken);

        return true;
    }
}
