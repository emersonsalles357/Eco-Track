using System.Globalization;
using EcoTrack.Web;
using EcoTrack.Web.Interfaces;
using EcoTrack.Web.Security;
using EcoTrack.Web.Services;
using EcoTrack.Web.ViewModels;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

var ptBr = new CultureInfo("pt-BR");
CultureInfo.DefaultThreadCurrentCulture = ptBr;
CultureInfo.DefaultThreadCurrentUICulture = ptBr;

// Segurança e Sessão em memória (sem localStorage para JWT)
builder.Services.AddAuthorizationCore();
builder.Services.AddSingleton<ISessionStore, InMemorySessionStore>();
builder.Services.AddScoped<AuthenticationStateProvider, EcoTrackAuthStateProvider>();
builder.Services.AddScoped<JwtAuthorizationMessageHandler>();

// HttpClient mesma origem com anexação automática de Bearer e tratamento de 401
builder.Services.AddScoped(sp =>
{
    var handler = sp.GetRequiredService<JwtAuthorizationMessageHandler>();
    handler.InnerHandler = new HttpClientHandler();
    return new HttpClient(handler)
    {
        BaseAddress = new Uri(builder.HostEnvironment.BaseAddress),
        Timeout = TimeSpan.FromSeconds(30)
    };
});

// Serviços de integração HTTP
builder.Services.AddScoped<IAuthApiService, AuthApiService>();
builder.Services.AddScoped<IIndicadoresApiService, IndicadoresApiService>();
builder.Services.AddScoped<IPontoColetaApiService, PontoColetaApiService>();
builder.Services.AddScoped<ITipoResiduoApiService, TipoResiduoApiService>();
builder.Services.AddScoped<IResiduoApiService, ResiduoApiService>();
builder.Services.AddScoped<IColetaApiService, ColetaApiService>();
builder.Services.AddScoped<IAlertaApiService, AlertaApiService>();

// Serviços de UI
builder.Services.AddSingleton<IToastService, ToastService>();
builder.Services.AddScoped<IThemeService, ThemeService>();
builder.Services.AddScoped<IChartJsInteropService, ChartJsInteropService>();

// ViewModels (MVVM)
builder.Services.AddTransient<LoginViewModel>();
builder.Services.AddTransient<DashboardViewModel>();
builder.Services.AddTransient<PontosColetaViewModel>();
builder.Services.AddTransient<ResiduosViewModel>();
builder.Services.AddTransient<ColetasViewModel>();
builder.Services.AddTransient<AlertasViewModel>();
builder.Services.AddTransient<ApiDocsViewModel>();

await builder.Build().RunAsync();
