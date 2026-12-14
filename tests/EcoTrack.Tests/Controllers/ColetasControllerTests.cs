using EcoTrack.API.Controllers;
using EcoTrack.API.Interfaces;
using EcoTrack.API.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace EcoTrack.Tests.Controllers;

public class ColetasControllerTests
{
    private sealed class FakeColetaService : IColetaService
    {
        public Task<PagedResultViewModel<ColetaResiduoViewModel>> ListarColetasAsync(
            ColetaFiltroViewModel filtro,
            CancellationToken cancellationToken)
        {
            var coleta = new ColetaResiduoViewModel
            {
                Id = 1,
                PontoColetaId = 7,
                PontoColetaNome = "Ponto Teste",
                TipoResiduoId = 3,
                TipoResiduoNome = "Plástico",
                QuantidadeColetadaKg = 10m,
                DataHoraColetaUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                DestinacaoFinal = "Reciclagem",
                ResponsavelColeta = "Responsável Teste"
            };

            return Task.FromResult(
                PagedResultViewModel<ColetaResiduoViewModel>.Create(new[] { coleta }, 1, 10, 1));
        }

        public Task<ColetaRegistradaViewModel> RegistrarColetaAsync(
            RegistrarColetaViewModel request,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(new ColetaRegistradaViewModel
            {
                Id = 1,
                Coleta = new ColetaResiduoViewModel
                {
                    Id = 1,
                    PontoColetaId = 7,
                    PontoColetaNome = "Ponto Teste",
                    TipoResiduoId = request.TipoResiduoId,
                    TipoResiduoNome = "Plástico",
                    QuantidadeColetadaKg = request.QuantidadeColetadaKg,
                    DataHoraColetaUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                    DestinacaoFinal = request.DestinacaoFinal,
                    ResponsavelColeta = request.ResponsavelColeta
                },
                PontoColetaAtualizado = new PontoColetaViewModel { Id = 7, Nome = "Ponto Teste" },
                SaldoRestanteTipoResiduoKg = 5m
            });
        }
    }

    [Fact]
    public async Task Listar_ReturnsHttp200OkWithPagedResult()
    {
        // Arrange
        var controller = new ColetasController(new FakeColetaService());

        // Act
        var result = await controller.Listar(new ColetaFiltroViewModel(), CancellationToken.None);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(200, okResult.StatusCode);

        var viewModel = Assert.IsType<PagedResultViewModel<ColetaResiduoViewModel>>(okResult.Value);
        Assert.Single(viewModel.Items);
        Assert.Equal(1, viewModel.TotalItems);
    }

    [Fact]
    public async Task Registrar_ReturnsHttp201CreatedWithResult()
    {
        // Arrange
        var controller = new ColetasController(new FakeColetaService());
        var request = new RegistrarColetaViewModel
        {
            PontoColetaId = 7,
            TipoResiduoId = 3,
            QuantidadeColetadaKg = 10m,
            DestinacaoFinal = "Reciclagem",
            ResponsavelColeta = "Responsável Teste"
        };

        // Act
        var result = await controller.Registrar(request, CancellationToken.None);

        // Assert
        var createdResult = Assert.IsType<CreatedResult>(result.Result);
        Assert.Equal(201, createdResult.StatusCode);

        var viewModel = Assert.IsType<ColetaRegistradaViewModel>(createdResult.Value);
        Assert.Equal(7, viewModel.Coleta.PontoColetaId);
    }
}
