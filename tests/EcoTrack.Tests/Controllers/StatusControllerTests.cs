using EcoTrack.API.Controllers;
using EcoTrack.API.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace EcoTrack.Tests.Controllers;

public class StatusControllerTests
{
    private sealed class FakeHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = "EcoTrack.API";
        public string ContentRootPath { get; set; } = string.Empty;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    [Fact]
    public void GetStatus_ReturnsHttp200OkWithOperationalViewModel()
    {
        // Arrange
        var controller = new StatusController(new FakeHostEnvironment());

        // Act
        var result = controller.GetStatus();

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(200, okResult.StatusCode);

        var viewModel = Assert.IsType<ApiStatusViewModel>(okResult.Value);
        Assert.Equal("EcoTrack.API", viewModel.Application);
        Assert.Equal("Operational", viewModel.Status);
    }
}
