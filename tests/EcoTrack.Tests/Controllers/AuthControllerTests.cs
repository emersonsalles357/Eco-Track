using EcoTrack.API.Controllers;
using EcoTrack.API.Interfaces;
using EcoTrack.API.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace EcoTrack.Tests.Controllers;

public class AuthControllerTests
{
    private sealed class FakeAuthService : IAuthService
    {
        public Task<LoginResponseViewModel> AutenticarAsync(
            LoginRequestViewModel request,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(new LoginResponseViewModel
            {
                AccessToken = "test-token",
                TokenType = "Bearer",
                ExpiresIn = 1800,
                ExpiresAtUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                Usuario = new UsuarioAutenticadoViewModel
                {
                    Id = 1,
                    Nome = "Usuario Teste",
                    Email = request.Email,
                    PerfilAcesso = "Admin"
                }
            });
        }
    }

    [Fact]
    public async Task Login_ReturnsHttp200OkWithLoginResponse()
    {
        // Arrange
        var controller = new AuthController(new FakeAuthService());
        var request = new LoginRequestViewModel
        {
            Email = "usuario@ecotrack.test",
            Senha = "senha-teste"
        };

        // Act
        var result = await controller.Login(request, CancellationToken.None);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(200, okResult.StatusCode);

        var viewModel = Assert.IsType<LoginResponseViewModel>(okResult.Value);
        Assert.Equal("test-token", viewModel.AccessToken);
        Assert.Equal("Bearer", viewModel.TokenType);
        Assert.Equal(1800, viewModel.ExpiresIn);
        Assert.Equal("usuario@ecotrack.test", viewModel.Usuario.Email);
    }
}
