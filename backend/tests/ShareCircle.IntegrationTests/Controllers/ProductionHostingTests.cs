using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using ShareCircle.Application.DTOs.Auth;

namespace ShareCircle.IntegrationTests.Controllers;

public sealed class ProductionHostingTests
{
    [Fact]
    public async Task PrivateDemo_ServesSpaAndHealth_ButRejectsRegistration()
    {
        using var temporary = new TemporaryDirectory();
        var root = temporary.Root;
        var webRoot = Directory.CreateDirectory(Path.Combine(root.FullName, "wwwroot"));
        var keys = Directory.CreateDirectory(Path.Combine(root.FullName, "keys"));
        await File.WriteAllTextAsync(Path.Combine(webRoot.FullName, "index.html"), "<html><body>ShareCircle test entry</body></html>");

        var certificatePath = Path.Combine(root.FullName, "keys.pfx");
        var certificatePassword = Guid.NewGuid().ToString("N");
        using (var rsa = RSA.Create(2048))
        {
            var request = new CertificateRequest("CN=ShareCircle test", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(2));
            await File.WriteAllBytesAsync(certificatePath, certificate.Export(X509ContentType.Pfx, certificatePassword));
        }

        var settings = new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = "Host=localhost;Database=unused;Username=unused;Password=unused",
            ["Jwt:SecretKey"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
            ["Otp:SecretKey"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
            ["Jwt:Issuer"] = "ShareCircle.API",
            ["Jwt:Audience"] = "ShareCircle.Client",
            ["Jwt:AccessTokenExpirationMinutes"] = "15",
            ["Jwt:RefreshTokenExpirationDays"] = "7",
            ["AllowedHosts"] = "*",
            ["RENDER"] = "true",
            ["RENDER_EXTERNAL_HOSTNAME"] = "sharecircle-test.onrender.com",
            ["Identity:SeedRoles"] = "false",
            ["DataProtection:KeysPath"] = keys.FullName,
            ["DataProtection:CertificatePath"] = certificatePath,
            ["DataProtection:CertificatePassword"] = certificatePassword,
            ["DemoAccess:Passphrase"] = "an-invited-visitor-test-passphrase"
        };

        using var factory = new PrivateDemoFactory(root.FullName, settings);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://sharecircle-test.onrender.com"),
            AllowAutoRedirect = false
        });

        Assert.Equal(HttpStatusCode.Redirect, (await client.GetAsync("/")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/nonexistent")).StatusCode);
        Assert.Contains("Demo passphrase", await client.GetStringAsync("/demo-access"));
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsync("/demo-access",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["passphrase"] = "incorrect"
            }))).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await client.PostAsync("/demo-access",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["passphrase"] = "an-invited-visitor-test-passphrase"
            }))).StatusCode);
        Assert.Contains("ShareCircle test entry", await client.GetStringAsync("/"));
        Assert.Contains("ShareCircle test entry", await client.GetStringAsync("/listings/item-1"));
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/nonexistent")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/live")).StatusCode);

        var registration = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest
        {
            FirstName = "Demo",
            LastName = "Visitor",
            Email = "demo@example.test",
            PhoneNumber = "+12025550123",
            Password = "Example@123",
            ConfirmPassword = "Example@123"
        });
        Assert.Equal(HttpStatusCode.Forbidden, registration.StatusCode);
    }

    private sealed class PrivateDemoFactory(string contentRoot, IDictionary<string, string?> settings)
        : WebApplicationFactory<Program>
    {
        protected override IHost CreateHost(IHostBuilder builder)
        {
            builder.ConfigureHostConfiguration(config => config.AddInMemoryCollection(settings));
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(settings));
            return base.CreateHost(builder);
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Production");
            builder.UseContentRoot(contentRoot);
        }
    }

    private sealed class TemporaryDirectory : IDisposable
    {
        public DirectoryInfo Root { get; } = Directory.CreateTempSubdirectory("sharecircle-host-");

        public void Dispose()
        {
            var tempRoot = Path.GetFullPath(Path.GetTempPath());
            if (!Root.FullName.StartsWith(tempRoot, StringComparison.OrdinalIgnoreCase) ||
                !Root.Name.StartsWith("sharecircle-host-", StringComparison.Ordinal))
                throw new InvalidOperationException("Unexpected test directory.");

            Root.Delete(recursive: true);
        }
    }
}
