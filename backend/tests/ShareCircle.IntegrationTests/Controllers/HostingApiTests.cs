using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using ShareCircle.IntegrationTests.Fixtures;

namespace ShareCircle.IntegrationTests.Controllers;

[Collection("Database Integration")]
public sealed class HostingApiTests : IClassFixture<DatabaseFixture>
{
    private readonly DatabaseFixture _database;

    public HostingApiTests(DatabaseFixture database) => _database = database;

    [Theory]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    public async Task HealthEndpoint_ReportsHealthy(string path)
    {
        using var factory = new ShareCircleApiFactory(_database);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });

        var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
