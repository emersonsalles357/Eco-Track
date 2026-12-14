using EcoTrack.API.Controllers;
using EcoTrack.API.Interfaces;
using EcoTrack.API.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace EcoTrack.Tests.Controllers;

public class TiposResiduoControllerTests
{
    private sealed class FakeTipoResiduoService : ITipoResiduoService
    {
        public Task<PagedResultViewModel<TipoResiduoViewModel>> ListarAsync(
            TipoResiduoFiltroViewModel filtro,
            CancellationToken cancellationToken)
        {
            var item = new TipoResiduoViewModel
            {
                Id = 1,
                Nome = "Papel",
                Categoria = "Reciclável",
                Reciclavel = true,
                Perigoso = false,
                OrientacaoDescarte = "Encaminhar à coleta seletiva."
            };

            var result = PagedResultViewModel<TipoResiduoViewModel>.Create(new[] { item }, 1, 10, 1);
            return Task.FromResult(result);
        }
    }

    [Fact]
    public async Task Listar_ReturnsHttp200OkWithPagedTiposResiduo()
    {
        // Arrange
        var controller = new TiposResiduoController(new FakeTipoResiduoService());

        // Act
        var result = await controller.Listar(new TipoResiduoFiltroViewModel(), CancellationToken.None);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(200, okResult.StatusCode);

        var viewModel = Assert.IsType<PagedResultViewModel<TipoResiduoViewModel>>(okResult.Value);
        Assert.Equal(1, viewModel.TotalItems);
        var item = Assert.Single(viewModel.Items);
        Assert.Equal("Papel", item.Nome);
    }
}
