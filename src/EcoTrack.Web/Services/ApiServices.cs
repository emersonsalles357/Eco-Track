using System.Globalization;
using EcoTrack.Web.Interfaces;
using EcoTrack.Web.Models;

namespace EcoTrack.Web.Services;

public sealed class AuthApiService : ApiHttpClientBase, IAuthApiService
{
    public AuthApiService(HttpClient httpClient) : base(httpClient) { }

    public Task<ApiResult<LoginResponseModel>> LoginAsync(LoginRequestModel request, CancellationToken cancellationToken = default)
        => PostAsync<LoginRequestModel, LoginResponseModel>("api/auth/login", request, cancellationToken);
}

public sealed class IndicadoresApiService : ApiHttpClientBase, IIndicadoresApiService
{
    public IndicadoresApiService(HttpClient httpClient) : base(httpClient) { }

    public Task<ApiResult<IndicadoresEsgModel>> ObterAsync(IndicadoresFiltroModel filtro, CancellationToken cancellationToken = default)
    {
        var url = BuildQueryString("api/indicadores", new[]
        {
            ("pontoColetaId", filtro.PontoColetaId?.ToString(CultureInfo.InvariantCulture)),
            ("dataInicioUtc", FormatUtcIso(filtro.DataInicioUtc)),
            ("dataFimUtc", FormatUtcIso(filtro.DataFimUtc))
        });

        return GetAsync<IndicadoresEsgModel>(url, cancellationToken);
    }

    public Task<ApiResult<ApiStatusModel>> ObterStatusApiAsync(CancellationToken cancellationToken = default)
        => GetAsync<ApiStatusModel>("api/status", cancellationToken);
}

public sealed class PontoColetaApiService : ApiHttpClientBase, IPontoColetaApiService
{
    public PontoColetaApiService(HttpClient httpClient) : base(httpClient) { }

    public Task<ApiResult<PagedResultModel<PontoColetaModel>>> ListarAsync(PontoColetaFiltroModel filtro, CancellationToken cancellationToken = default)
    {
        var url = BuildQueryString("api/pontos-coleta", new[]
        {
            ("page", filtro.Page.ToString(CultureInfo.InvariantCulture)),
            ("pageSize", filtro.PageSize.ToString(CultureInfo.InvariantCulture)),
            ("nome", filtro.Nome?.Trim()),
            ("status", filtro.Status),
            ("percentualMinimoOcupacao", filtro.PercentualMinimoOcupacao?.ToString("0.##", CultureInfo.InvariantCulture))
        });

        return GetAsync<PagedResultModel<PontoColetaModel>>(url, cancellationToken);
    }
}

public sealed class TipoResiduoApiService : ApiHttpClientBase, ITipoResiduoApiService
{
    public TipoResiduoApiService(HttpClient httpClient) : base(httpClient) { }

    public Task<ApiResult<PagedResultModel<TipoResiduoModel>>> ListarAsync(TipoResiduoFiltroModel filtro, CancellationToken cancellationToken = default)
    {
        var url = BuildQueryString("api/tipos-residuo", new[]
        {
            ("page", filtro.Page.ToString(CultureInfo.InvariantCulture)),
            ("pageSize", filtro.PageSize.ToString(CultureInfo.InvariantCulture)),
            ("nome", filtro.Nome?.Trim()),
            ("categoria", filtro.Categoria?.Trim()),
            ("reciclavel", filtro.Reciclavel?.ToString().ToLowerInvariant()),
            ("perigoso", filtro.Perigoso?.ToString().ToLowerInvariant())
        });

        return GetAsync<PagedResultModel<TipoResiduoModel>>(url, cancellationToken);
    }
}

public sealed class ResiduoApiService : ApiHttpClientBase, IResiduoApiService
{
    public ResiduoApiService(HttpClient httpClient) : base(httpClient) { }

    public Task<ApiResult<PagedResultModel<DepositoResiduoModel>>> ListarAsync(DepositoFiltroModel filtro, CancellationToken cancellationToken = default)
    {
        var url = BuildQueryString("api/residuos", new[]
        {
            ("page", filtro.Page.ToString(CultureInfo.InvariantCulture)),
            ("pageSize", filtro.PageSize.ToString(CultureInfo.InvariantCulture)),
            ("pontoColetaId", filtro.PontoColetaId?.ToString(CultureInfo.InvariantCulture)),
            ("tipoResiduoId", filtro.TipoResiduoId?.ToString(CultureInfo.InvariantCulture)),
            ("dataInicioUtc", FormatUtcIso(filtro.DataInicioUtc)),
            ("dataFimUtc", FormatUtcIso(filtro.DataFimUtc)),
            ("reciclavel", filtro.Reciclavel?.ToString().ToLowerInvariant()),
            ("perigoso", filtro.Perigoso?.ToString().ToLowerInvariant())
        });

        return GetAsync<PagedResultModel<DepositoResiduoModel>>(url, cancellationToken);
    }

    public Task<ApiResult<DepositoRegistradoModel>> RegistrarAsync(RegistrarDepositoModel request, CancellationToken cancellationToken = default)
    {
        var payload = new
        {
            pontoColetaId = request.PontoColetaId,
            tipoResiduoId = request.TipoResiduoId,
            quantidadeKg = Math.Round(request.QuantidadeKg, 2, MidpointRounding.AwayFromZero),
            observacoes = string.IsNullOrWhiteSpace(request.Observacoes) ? null : request.Observacoes.Trim()
        };

        return PostAsync<object, DepositoRegistradoModel>("api/residuos", payload, cancellationToken);
    }
}

public sealed class ColetaApiService : ApiHttpClientBase, IColetaApiService
{
    public ColetaApiService(HttpClient httpClient) : base(httpClient) { }

    public Task<ApiResult<PagedResultModel<ColetaResiduoModel>>> ListarAsync(ColetaFiltroModel filtro, CancellationToken cancellationToken = default)
    {
        var url = BuildQueryString("api/coletas", new[]
        {
            ("page", filtro.Page.ToString(CultureInfo.InvariantCulture)),
            ("pageSize", filtro.PageSize.ToString(CultureInfo.InvariantCulture)),
            ("pontoColetaId", filtro.PontoColetaId?.ToString(CultureInfo.InvariantCulture)),
            ("tipoResiduoId", filtro.TipoResiduoId?.ToString(CultureInfo.InvariantCulture)),
            ("dataInicioUtc", FormatUtcIso(filtro.DataInicioUtc)),
            ("dataFimUtc", FormatUtcIso(filtro.DataFimUtc)),
            ("destinacaoFinal", filtro.DestinacaoFinal?.Trim())
        });

        return GetAsync<PagedResultModel<ColetaResiduoModel>>(url, cancellationToken);
    }

    public Task<ApiResult<ColetaRegistradaModel>> RegistrarAsync(RegistrarColetaModel request, CancellationToken cancellationToken = default)
    {
        var payload = new
        {
            pontoColetaId = request.PontoColetaId,
            tipoResiduoId = request.TipoResiduoId,
            quantidadeColetadaKg = Math.Round(request.QuantidadeColetadaKg, 2, MidpointRounding.AwayFromZero),
            destinacaoFinal = request.DestinacaoFinal.Trim(),
            responsavelColeta = request.ResponsavelColeta.Trim(),
            observacoes = string.IsNullOrWhiteSpace(request.Observacoes) ? null : request.Observacoes.Trim()
        };

        return PostAsync<object, ColetaRegistradaModel>("api/coletas", payload, cancellationToken);
    }
}

public sealed class AlertaApiService : ApiHttpClientBase, IAlertaApiService
{
    public AlertaApiService(HttpClient httpClient) : base(httpClient) { }

    public Task<ApiResult<PagedResultModel<AlertaAmbientalModel>>> ListarAsync(AlertaFiltroModel filtro, CancellationToken cancellationToken = default)
    {
        var url = BuildQueryString("api/alertas", new[]
        {
            ("page", filtro.Page.ToString(CultureInfo.InvariantCulture)),
            ("pageSize", filtro.PageSize.ToString(CultureInfo.InvariantCulture)),
            ("pontoColetaId", filtro.PontoColetaId?.ToString(CultureInfo.InvariantCulture)),
            ("severidade", filtro.Severidade),
            ("tipoAlerta", filtro.TipoAlerta?.Trim()),
            ("status", filtro.Status)
        });

        return GetAsync<PagedResultModel<AlertaAmbientalModel>>(url, cancellationToken);
    }

    public Task<ApiResult<ResolverAlertaResultadoModel>> ResolverAsync(int alertaId, CancellationToken cancellationToken = default)
        => PatchAsync<ResolverAlertaResultadoModel>($"api/alertas/{alertaId}/resolver", cancellationToken);
}
