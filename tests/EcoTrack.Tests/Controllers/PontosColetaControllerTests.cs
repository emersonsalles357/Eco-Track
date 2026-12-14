using EcoTrack.API.Controllers;
using EcoTrack.API.Interfaces;
using EcoTrack.API.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace EcoTrack.Tests.Controllers;

public class PontosColetaControllerTests
{
    private sealed class FakePontoColetaService : IPontoColetaService
    {
        public Task<PagedResultViewModel<PontoColetaViewModel>> ListarAsync(
            PontoColetaFiltroViewModel filtro,
            CancellationToken cancellationToken)
        {
            var item = new PontoColetaViewModel
            {
                Id = 1,
                Nome = "Ecoponto Teste",
                CapacidadeMaximaKg = 1000m,
                QuantidadeArmazenadaKg = 500m,
                Status = "Ativo"
            };

            var result = PagedResultViewModel<PontoColetaViewModel>.Create(new[] { item }, 1, 10, 1);
            return Task.FromResult(result);
        }
    }

    [Fact]
    public async Task Listar_ReturnsHttp200OkWithPagedPontosColeta()
    {
        // Arrange
        var controller = new PontosColetaController(new FakePontoColetaService());

        // Act
        var result = await controller.Listar(new PontoColetaFiltroViewModel(), CancellationToken.None);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(200, okResult.StatusCode);

        var viewModel = Assert.IsType<PagedResultViewModel<PontoColetaViewModel>>(okResult.Value);
        Assert.Equal(1, viewModel.TotalItems);
        var item = Assert.Single(viewModel.Items);
        Assert.Equal("Ecoponto Teste", item.Nome);
    }
}
