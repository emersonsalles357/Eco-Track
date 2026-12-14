using EcoTrack.API.Controllers;
using EcoTrack.API.Interfaces;
using EcoTrack.API.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace EcoTrack.Tests.Controllers;

public class IndicadoresControllerTests
{
    private sealed class FakeIndicadoresService : IIndicadoresService
    {
        public Task<IndicadoresEsgViewModel> ObterIndicadoresAsync(
            IndicadoresFiltroViewModel filtro,
            CancellationToken cancellationToken)
        {
            var viewModel = new IndicadoresEsgViewModel
            {
                FiltroPontoColetaId = 1,
                GeradoEmUtc = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc),
                EstoqueAtual = new EstoqueAtualIndicadoresViewModel
                {
                    TotalPontosColeta = 2,
                    TotalPontosAtivos = 2,
                    CapacidadeTotalPontosAtivosKg = 2000m,
                    QuantidadeAtualmenteArmazenadaKg = 750m,
                    PercentualOcupacaoGlobal = 37.5m,
                    TotalAlertasAtivos = 0,
                    TotalAlertasCriticos = 0
                },
                MovimentacaoPeriodo = new MovimentacaoPeriodoIndicadoresViewModel
                {
                    QuantidadeDepositadaKg = 400m,
                    QuantidadeColetadaKg = 350m,
                    QuantidadeEfetivamenteRecicladaKg = 300m,
                    PercentualReciclagemSobreColetado = 85.71m
                }
            };

            return Task.FromResult(viewModel);
        }
    }

    [Fact]
    public async Task Obter_ReturnsHttp200OkWithIndicadoresEsgViewModel()
    {
        // Arrange
        var controller = new IndicadoresController(new FakeIndicadoresService());

        // Act
        var result = await controller.Obter(new IndicadoresFiltroViewModel(), CancellationToken.None);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(200, okResult.StatusCode);

        var viewModel = Assert.IsType<IndicadoresEsgViewModel>(okResult.Value);
        Assert.NotNull(viewModel.EstoqueAtual);
        Assert.NotNull(viewModel.MovimentacaoPeriodo);
        Assert.Equal(2, viewModel.EstoqueAtual.TotalPontosColeta);
        Assert.Equal(350m, viewModel.MovimentacaoPeriodo.QuantidadeColetadaKg);
    }
}
