using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EcoTrack.Web.Models;

namespace EcoTrack.Web.Services;

public abstract class ApiHttpClientBase
{
    protected static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    protected HttpClient HttpClient { get; }

    protected ApiHttpClientBase(HttpClient httpClient)
    {
        HttpClient = httpClient;
    }

    protected async Task<ApiResult<T>> GetAsync<T>(string uri, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await HttpClient.GetAsync(uri, cancellationToken);
            return await HandleResponseAsync<T>(response, cancellationToken);
        }
        catch (HttpRequestException)
        {
            return ApiResult<T>.Fail(
                0,
                "API indisponível",
                "Não foi possível conectar ao servidor do EcoTrack. Verifique se o serviço está em execução e tente novamente.");
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return ApiResult<T>.Fail(
                HttpStatusCode.RequestTimeout,
                "Tempo limite excedido",
                "O servidor demorou mais do que o esperado para responder. Tente novamente.");
        }
    }

    protected async Task<ApiResult<TResponse>> PostAsync<TRequest, TResponse>(
        string uri,
        TRequest payload,
        CancellationToken cancellationToken)
    {
        try
        {
            using var response = await HttpClient.PostAsJsonAsync(uri, payload, JsonOptions, cancellationToken);
            return await HandleResponseAsync<TResponse>(response, cancellationToken);
        }
        catch (HttpRequestException)
        {
            return ApiResult<TResponse>.Fail(
                0,
                "API indisponível",
                "Não foi possível conectar ao servidor do EcoTrack. Verifique a disponibilidade da API e tente novamente.");
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return ApiResult<TResponse>.Fail(
                HttpStatusCode.RequestTimeout,
                "Tempo limite excedido",
                "A operação excedeu o tempo limite de resposta. Tente novamente.");
        }
    }

    protected async Task<ApiResult<TResponse>> PatchAsync<TResponse>(string uri, CancellationToken cancellationToken)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Patch, uri);
            using var response = await HttpClient.SendAsync(request, cancellationToken);
            return await HandleResponseAsync<TResponse>(response, cancellationToken);
        }
        catch (HttpRequestException)
        {
            return ApiResult<TResponse>.Fail(
                0,
                "API indisponível",
                "Não foi possível conectar ao servidor do EcoTrack. Tente novamente em instantes.");
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return ApiResult<TResponse>.Fail(
                HttpStatusCode.RequestTimeout,
                "Tempo limite excedido",
                "A solicitação excedeu o tempo limite. Tente novamente.");
        }
    }

    private static async Task<ApiResult<T>> HandleResponseAsync<T>(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var rawContent = await response.Content.ReadAsStringAsync(cancellationToken);

        if (response.IsSuccessStatusCode)
        {
            if (string.IsNullOrWhiteSpace(rawContent))
            {
                return ApiResult<T>.Fail(
                    response.StatusCode,
                    "Resposta vazia",
                    "A API retornou uma resposta sem conteúdo inesperado.");
            }

            try
            {
                var data = JsonSerializer.Deserialize<T>(rawContent, JsonOptions);
                if (data is not null)
                {
                    return ApiResult<T>.Ok(data, response.StatusCode);
                }
            }
            catch (JsonException)
            {
                return ApiResult<T>.Fail(
                    HttpStatusCode.InternalServerError,
                    "Erro ao interpretar resposta",
                    "Não foi possível processar os dados retornados pelo servidor.");
            }
        }

        ApiProblemDetails? problem = null;
        if (!string.IsNullOrWhiteSpace(rawContent))
        {
            try
            {
                problem = JsonSerializer.Deserialize<ApiProblemDetails>(rawContent, JsonOptions);
            }
            catch (JsonException)
            {
                // Resposta não-JSON
            }
        }

        var validationErrors = new List<string>();
        if (problem?.Errors is not null)
        {
            foreach (var entry in problem.Errors.Values)
            {
                validationErrors.AddRange(entry.Where(e => !string.IsNullOrWhiteSpace(e)));
            }
        }

        int? retryAfterSeconds = ExtractRetryAfterSeconds(response);

        var (fallbackTitle, fallbackMessage) = GetDefaultErrorText(response.StatusCode, retryAfterSeconds);
        var title = !string.IsNullOrWhiteSpace(problem?.Title) ? problem.Title! : fallbackTitle;
        var detail = !string.IsNullOrWhiteSpace(problem?.Detail) ? problem.Detail! : fallbackMessage;

        return ApiResult<T>.Fail(response.StatusCode, title, detail, validationErrors, retryAfterSeconds);
    }

    private static int? ExtractRetryAfterSeconds(HttpResponseMessage response)
    {
        if (response.Headers.RetryAfter?.Delta is TimeSpan delta)
        {
            return Math.Max(1, (int)Math.Ceiling(delta.TotalSeconds));
        }

        if (response.Headers.TryGetValues("Retry-After", out var values))
        {
            var first = values.FirstOrDefault();
            if (int.TryParse(first, NumberStyles.Integer, CultureInfo.InvariantCulture, out var seconds))
            {
                return Math.Max(1, seconds);
            }
        }

        return null;
    }

    private static (string Title, string Message) GetDefaultErrorText(HttpStatusCode statusCode, int? retryAfter) =>
        statusCode switch
        {
            HttpStatusCode.BadRequest => ("Dados inválidos", "Revise os dados informados e tente novamente."),
            HttpStatusCode.Unauthorized => ("Não autenticado", "Credenciais inválidas ou sessão expirada."),
            HttpStatusCode.Forbidden => ("Acesso negado", "Seu perfil não possui permissão para executar esta operação."),
            HttpStatusCode.NotFound => ("Registro não encontrado", "O recurso solicitado não foi localizado."),
            HttpStatusCode.Conflict => ("Conflito operacional", "A operação não pôde ser concluída devido às regras ambientais vigentes."),
            (HttpStatusCode)429 => (
                "Muitas tentativas",
                retryAfter.HasValue
                    ? $"Limite de requisições excedido. Aguarde {retryAfter.Value} segundo(s) antes de tentar novamente."
                    : "Limite de requisições excedido. Aguarde alguns instantes e tente novamente."),
            _ => ("Erro no servidor", "Ocorreu um erro inesperado ao comunicar com a API. Tente novamente.")
        };

    protected static string BuildQueryString(string basePath, IEnumerable<(string Key, string? Value)> parameters)
    {
        var parts = parameters
            .Where(p => !string.IsNullOrWhiteSpace(p.Value))
            .Select(p => $"{Uri.EscapeDataString(p.Key)}={Uri.EscapeDataString(p.Value!)}")
            .ToList();

        return parts.Count == 0 ? basePath : $"{basePath}?{string.Join("&", parts)}";
    }

    protected static string? FormatUtcIso(DateTime? value) =>
        value.HasValue ? value.Value.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture) : null;
}
