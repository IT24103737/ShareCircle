using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Npgsql;
using ShareCircle.Infrastructure.Persistence;
using Xunit;

namespace ShareCircle.IntegrationTests.Fixtures;

public class DatabaseFixture : IAsyncLifetime
{
    private readonly string _connectionString;

    public string ConnectionString => _connectionString;

    public DatabaseFixture()
    {
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets<DatabaseFixture>(optional: true)
            .AddEnvironmentVariables()
            .Build();

        _connectionString =
            configuration.GetConnectionString("TestConnection")
            ?? throw new InvalidOperationException(
                "Test database connection string is not configured.");

        // Prevent tests from accidentally using the development database
        var connectionBuilder =
            new NpgsqlConnectionStringBuilder(_connectionString);

        if (connectionBuilder.Database != "sharecircle_test")
        {
            throw new InvalidOperationException(
                "Integration tests must use the sharecircle_test database.");
        }
    }

    public ApplicationDbContext CreateContext()
    {
        var options =
            new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseNpgsql(_connectionString)
                .Options;

        return new ApplicationDbContext(options);
    }

    public async Task InitializeAsync()
    {
        await using var context = CreateContext();

        await context.Database.MigrateAsync();
    }

    public Task DisposeAsync()
    {
        return Task.CompletedTask;
    }
}
