using System.Threading.RateLimiting;
using System.Net;
using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using ShareCircle.API.Extensions;
using ShareCircle.API.Health;
using ShareCircle.API;
using ShareCircle.Infrastructure;
using ShareCircle.Infrastructure.Identity;
using ShareCircle.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddJwtAuthentication();
builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database", tags: ["ready"]);

var trustedProxies = builder.Configuration.GetSection("ReverseProxy:KnownProxies").Get<string[]>() ?? [];
var demoAccessEnabled = builder.Environment.IsProduction() &&
    builder.Configuration.GetValue("DemoAccess:Enabled", true);
var demoPassphrase = builder.Configuration["DemoAccess:Passphrase"];
if (trustedProxies.Length > 0)
{
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        foreach (var address in trustedProxies)
        {
            if (!IPAddress.TryParse(address, out var proxy))
                throw new InvalidOperationException("ReverseProxy:KnownProxies must contain IP addresses.");
            options.KnownProxies.Add(proxy);
        }
    });
}

if (builder.Environment.IsProduction())
{
    var allowedHosts = builder.Configuration["AllowedHosts"];
    if ((string.IsNullOrWhiteSpace(allowedHosts) || allowedHosts == "*") &&
        builder.Configuration.GetValue<bool>("RENDER"))
    {
        var renderHost = builder.Configuration["RENDER_EXTERNAL_HOSTNAME"];
        if (!string.IsNullOrWhiteSpace(renderHost) &&
            renderHost.EndsWith(".onrender.com", StringComparison.OrdinalIgnoreCase) &&
            Uri.CheckHostName(renderHost) == UriHostNameType.Dns)
        {
            builder.Configuration["AllowedHosts"] = renderHost;
        }
    }

    if (string.IsNullOrWhiteSpace(builder.Configuration["AllowedHosts"]) ||
        builder.Configuration["AllowedHosts"] == "*")
        throw new InvalidOperationException("Production requires an explicit AllowedHosts value.");

    var keyStorage = builder.Configuration["DataProtection:Storage"] ?? "FileSystem";

    var certificatePath = builder.Configuration["DataProtection:CertificatePath"];
    var certificateBase64 = builder.Configuration["DataProtection:CertificateBase64"];
    var certificatePassword = builder.Configuration["DataProtection:CertificatePassword"];
    if (string.IsNullOrWhiteSpace(certificatePassword) ||
        (string.IsNullOrWhiteSpace(certificateBase64) &&
         (string.IsNullOrWhiteSpace(certificatePath) || !Path.IsPathFullyQualified(certificatePath) ||
          !File.Exists(certificatePath))))
        throw new InvalidOperationException(
            "Production requires a Data Protection certificate and password supplied through secure configuration.");

    var certificate = string.IsNullOrWhiteSpace(certificateBase64)
        ? X509CertificateLoader.LoadPkcs12FromFile(certificatePath!, certificatePassword)
        : X509CertificateLoader.LoadPkcs12(Convert.FromBase64String(certificateBase64), certificatePassword);

    var dataProtection = builder.Services.AddDataProtection().SetApplicationName("ShareCircle");
    if (string.Equals(keyStorage, "Database", StringComparison.OrdinalIgnoreCase))
    {
        dataProtection.PersistKeysToDbContext<ApplicationDbContext>();
    }
    else if (string.Equals(keyStorage, "FileSystem", StringComparison.OrdinalIgnoreCase))
    {
        var keyPath = builder.Configuration["DataProtection:KeysPath"];
        if (string.IsNullOrWhiteSpace(keyPath) || !Path.IsPathFullyQualified(keyPath) ||
            !Directory.Exists(keyPath))
            throw new InvalidOperationException(
                "Production requires DataProtection:KeysPath to be an existing absolute directory on persistent storage.");
        dataProtection.PersistKeysToFileSystem(new DirectoryInfo(keyPath));
    }
    else
    {
        throw new InvalidOperationException("DataProtection:Storage must be FileSystem or Database.");
    }
    dataProtection.ProtectKeysWithCertificate(certificate);

    if (demoAccessEnabled)
    {
        if (string.IsNullOrWhiteSpace(demoPassphrase) || demoPassphrase.Length < 24)
            throw new InvalidOperationException("A private Production demo requires a passphrase of at least 24 characters.");
        DemoAccess.Configure(builder.Services);
    }
}

builder.Services.AddControllers();
builder.Services.AddOpenApi();

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode =
        StatusCodes.Status429TooManyRequests;

    options.AddPolicy("auth", context =>
    {
        var ipAddress =
            context.Connection.RemoteIpAddress?.ToString()
            ?? "unknown";

        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: ipAddress,
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 30,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });

    options.AddPolicy("demo-access", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(15),
            QueueLimit = 0,
            AutoReplenishment = true
        }));
});

var app = builder.Build();

// Initialize default roles
if (app.Configuration.GetValue<bool>("Identity:SeedRoles"))
{
    using var scope = app.Services.CreateScope();

    var roleManager = scope.ServiceProvider
        .GetRequiredService<RoleManager<IdentityRole<Guid>>>();

    await IdentitySeeder.SeedRolesAsync(roleManager);
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseForwardedHeaders();

if (app.Environment.IsProduction())
{
    app.UseHsts();
    if (demoAccessEnabled)
        app.Use(DemoAccess.Gate);
    app.UseDefaultFiles();
    app.UseStaticFiles();
}

// Render terminates TLS and redirects external HTTP before forwarding plain HTTP here.
// Redirecting that internal hop would cause a browser redirect loop.
if (!(app.Environment.IsProduction() && app.Configuration.GetValue<bool>("RENDER")))
    app.UseHttpsRedirection();

app.UseRouting();

app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
if (demoAccessEnabled)
    DemoAccess.Map(app, demoPassphrase!);
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") });

if (app.Environment.IsProduction())
{
    app.Map("/api/{**path}", () => Results.NotFound());
    app.MapFallbackToFile("index.html");
}

app.Run();

public partial class Program
{
}
