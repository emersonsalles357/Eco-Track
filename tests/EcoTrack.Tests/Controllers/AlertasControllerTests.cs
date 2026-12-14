using EcoTrack.API.Controllers;
using EcoTrack.API.Interfaces;
using EcoTrack.API.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace EcoTrack.Tests.Controllers;

public class AlertasControllerTests
{
    private sealed class FakeAlertaService : IAlertaService
    {
        public Task<PagedResultViewModel<AlertaAmbientalViewModel>> ListarAlertasAsync(
            AlertaFiltroViewModel filtro,
            CancellationToken cancellationToken)
        {
            var alerta = new AlertaAmbientalViewModel
            {
                Id = 1,
                PontoColetaId = 2,
                PontoColetaNome = "Ponto Teste",
                TipoAlerta = "Capacidade",
                Mensagem = "Alerta de teste",
                NivelSeveridade = "Alta",
                Status = "Aberto",
                DataCriacaoUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            };

            return Task.FromResult(
                PagedResultViewModel<AlertaAmbientalViewModel>.Create(new[] { alerta }, 1, 10, 1));
        }

        public Task<ResolverAlertaResultadoViewModel> ResolverAlertaAsync(
            int id,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(new ResolverAlertaResultadoViewModel
            {
                Alerta = new AlertaAmbientalViewModel
                {
                    Id = id,
                    PontoColetaId = 2,
                    PontoColetaNome = "Ponto Teste",
                    TipoAlerta = "Capacidade",
                    Mensagem = "Alerta de teste",
                    NivelSeveridade = "Alta",
                    Status = "Resolvido",
                    DataCriacaoUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                    DataResolucaoUtc = new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc)
                },
                JaEstavaResolvido = true,
                MensagemOperacao = "Alerta já estava resolvido."
            });
        }
    }

    [Fact]
    public async Task Listar_ReturnsHttp200OkWithPagedResult()
    {
        // Arrange
        var controller = new AlertasController(new FakeAlertaService());

        // Act
        var result = await controller.Listar(new AlertaFiltroViewModel(), CancellationToken.None);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(200, okResult.StatusCode);

        var viewModel = Assert.IsType<PagedResultViewModel<AlertaAmbientalViewModel>>(okResult.Value);
        Assert.Single(viewModel.Items);
        Assert.Equal(1, viewModel.TotalItems);
    }

    [Fact]
    public async Task Resolver_ReturnsHttp200OkWithResult()
    {
        // Arrange
        var controller = new AlertasController(new FakeAlertaService());

        // Act
        var result = await controller.Resolver(1, CancellationToken.None);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(200, okResult.StatusCode);

        var viewModel = Assert.IsType<ResolverAlertaResultadoViewModel>(okResult.Value);
        Assert.True(viewModel.JaEstavaResolvido);
        Assert.Equal(1, viewModel.Alerta.Id);
    }
}
