using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ShareCircle.Infrastructure.Persistence;
using ShareCircle.IntegrationTests.Fixtures;

namespace ShareCircle.IntegrationTests;

public sealed class DataProtectionPersistenceTests(DatabaseFixture database)
    : IClassFixture<DatabaseFixture>
{
    [Fact]
    public void DatabaseKeyRing_SurvivesServiceRestart()
    {
        using var rsa = RSA.Create(2048);
        var request = new CertificateRequest("CN=ShareCircle key ring test", rsa,
            HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var certificate = request.CreateSelfSigned(
            DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(2));
        var applicationName = $"ShareCircle test {Guid.NewGuid():N}";

        using var first = CreateServices(applicationName, certificate);
        var payload = first.GetRequiredService<IDataProtectionProvider>()
            .CreateProtector("restart test").Protect("persisted");

        using var second = CreateServices(applicationName, certificate);
        var restored = second.GetRequiredService<IDataProtectionProvider>()
            .CreateProtector("restart test").Unprotect(payload);

        Assert.Equal("persisted", restored);
    }

    private ServiceProvider CreateServices(string applicationName, X509Certificate2 certificate)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(database.ConnectionString));
        services.AddDataProtection()
            .SetApplicationName(applicationName)
            .PersistKeysToDbContext<ApplicationDbContext>()
            .ProtectKeysWithCertificate(certificate);
        return services.BuildServiceProvider();
    }
}
