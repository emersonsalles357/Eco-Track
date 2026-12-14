using EcoTrack.API.Controllers;
using EcoTrack.API.Interfaces;
using EcoTrack.API.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace EcoTrack.Tests.Controllers;

public class ResiduosControllerTests
{
    private sealed class FakeResiduoService : IResiduoService
    {
        public Task<PagedResultViewModel<DepositoResiduoViewModel>> ListarDepositosAsync(
            DepositoFiltroViewModel filtro,
            CancellationToken cancellationToken)
        {
            var deposito = new DepositoResiduoViewModel
            {
                Id = 1,
                PontoColetaId = 7,
                PontoColetaNome = "Ponto Teste",
                TipoResiduoId = 3,
                TipoResiduoNome = "Plástico",
                Categoria = "Reciclável",
                Reciclavel = true,
                Perigoso = false,
                QuantidadeKg = 15m,
                DataHoraDepositoUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            };

            return Task.FromResult(
                PagedResultViewModel<DepositoResiduoViewModel>.Create(new[] { deposito }, 1, 10, 1));
        }

        public Task<DepositoRegistradoViewModel> RegistrarDepositoAsync(
            RegistrarDepositoViewModel request,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(new DepositoRegistradoViewModel
            {
                Id = 1,
                Deposito = new DepositoResiduoViewModel
                {
                    Id = 1,
                    PontoColetaId = 7,
                    PontoColetaNome = "Ponto Teste",
                    TipoResiduoId = request.TipoResiduoId,
                    TipoResiduoNome = "Plástico",
                    Categoria = "Reciclável",
                    Reciclavel = true,
                    Perigoso = false,
                    QuantidadeKg = request.QuantidadeKg,
                    DataHoraDepositoUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                },
                PontoColetaAtualizado = new PontoColetaViewModel { Id = 7, Nome = "Ponto Teste" }
            });
        }
    }

    [Fact]
    public async Task Listar_ReturnsHttp200OkWithPagedResult()
    {
        // Arrange
        var controller = new ResiduosController(new FakeResiduoService());

        // Act
        var result = await controller.Listar(new DepositoFiltroViewModel(), CancellationToken.None);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(200, okResult.StatusCode);

        var viewModel = Assert.IsType<PagedResultViewModel<DepositoResiduoViewModel>>(okResult.Value);
        Assert.Single(viewModel.Items);
        Assert.Equal(1, viewModel.TotalItems);
    }

    [Fact]
    public async Task Registrar_ReturnsHttp201CreatedWithResult()
    {
        // Arrange
        var controller = new ResiduosController(new FakeResiduoService());
        var request = new RegistrarDepositoViewModel
        {
            PontoColetaId = 7,
            TipoResiduoId = 3,
            QuantidadeKg = 15m
        };

        // Act
        var result = await controller.Registrar(request, CancellationToken.None);

        // Assert
        var createdResult = Assert.IsType<CreatedResult>(result.Result);
        Assert.Equal(201, createdResult.StatusCode);

        var viewModel = Assert.IsType<DepositoRegistradoViewModel>(createdResult.Value);
        Assert.Equal(7, viewModel.Deposito.PontoColetaId);
    }
}
