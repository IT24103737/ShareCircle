using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using ShareCircle.Application.Interfaces;

namespace ShareCircle.IntegrationTests.Fixtures;

public class ShareCircleApiFactory
    : WebApplicationFactory<Program>
{
    private readonly DatabaseFixture _database;

    public TestEmailService EmailService { get; } = new();

    public TestSmsService SmsService { get; } = new();

    internal byte[] JwtSigningKey { get; } = RandomNumberGenerator.GetBytes(32);

    public ShareCircleApiFactory(DatabaseFixture database)
    {
        _database = database;
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        using var context = _database.CreateContext();

        var connectionString =
            context.Database.GetConnectionString()
            ?? throw new InvalidOperationException(
                "Test database connection is unavailable.");

        var settings = new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] =
                connectionString,

            ["Otp:SecretKey"] =
                Convert.ToBase64String(new byte[32]),

            ["Jwt:SecretKey"] = Convert.ToBase64String(JwtSigningKey),

            ["Identity:SeedRoles"] = "true",

            ["Otp:ExpirationMinutes"] = "5",

            ["Otp:MaxAttempts"] = "5",

            ["Otp:ResendCooldownSeconds"] = "60",

            ["Onboarding:ExpirationMinutes"] = "30"
        };

        builder.ConfigureHostConfiguration(configuration =>
        {
            configuration.AddInMemoryCollection(settings);
        });

        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(settings);
        });

        return base.CreateHost(builder);
    }

    protected override void ConfigureWebHost(
        IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureTestServices(services =>
        {
            services.AddDataProtection().UseEphemeralDataProtectionProvider();
            services.RemoveAll<IEmailService>();
            services.RemoveAll<ISmsService>();

            services.AddSingleton<IEmailService>(EmailService);
            services.AddSingleton<ISmsService>(SmsService);
        });
    }
}
