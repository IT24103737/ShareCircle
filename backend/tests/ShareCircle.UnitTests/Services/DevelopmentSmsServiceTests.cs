using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using ShareCircle.Infrastructure.Services;
using Xunit;

namespace ShareCircle.UnitTests.Services;

public class DevelopmentSmsServiceTests
{
    private static DevelopmentSmsService CreateService(
        string environmentName)
    {
        var environment = new TestEnvironment
        {
            EnvironmentName = environmentName
        };

        return new DevelopmentSmsService(
            NullLogger<DevelopmentSmsService>.Instance,
            environment);
    }

    [Fact]
    public async Task SendAsync_InDevelopment_CompletesSuccessfully()
    {
        var service = CreateService("Development");

        await service.SendAsync(
            "+12025550123",
            "Test verification message.");
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    public async Task SendAsync_OutsideDevelopment_ThrowsException(
        string environmentName)
    {
        var service = CreateService(environmentName);

        await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await service.SendAsync(
                "+12025550123",
                "Test verification message."));
    }

    [Fact]
    public async Task SendAsync_EmptyPhoneNumber_ThrowsException()
    {
        var service = CreateService("Development");

        await Assert.ThrowsAsync<ArgumentException>(
            async () => await service.SendAsync(
                "",
                "Test verification message."));
    }

    [Fact]
    public async Task SendAsync_EmptyMessage_ThrowsException()
    {
        var service = CreateService("Development");

        await Assert.ThrowsAsync<ArgumentException>(
            async () => await service.SendAsync(
                "+12025550123",
                ""));
    }

    [Fact]
    public async Task SendAsync_CancelledRequest_ThrowsException()
    {
        var service = CreateService("Development");

        using var cancellation = new CancellationTokenSource();

        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            async () => await service.SendAsync(
                "+12025550123",
                "Test verification message.",
                cancellation.Token));
    }

    private sealed class TestEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Development";

        public string ApplicationName { get; set; } = "ShareCircle.Tests";

        public string ContentRootPath { get; set; } =
            Directory.GetCurrentDirectory();

        public IFileProvider ContentRootFileProvider { get; set; } =
            new NullFileProvider();
    }
}
