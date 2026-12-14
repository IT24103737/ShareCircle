using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ShareCircle.Application.Interfaces;

namespace ShareCircle.Infrastructure.Services;

public class DevelopmentSmsService : ISmsService
{
    private readonly ILogger<DevelopmentSmsService> _logger;
    private readonly IHostEnvironment _environment;

    public DevelopmentSmsService(
        ILogger<DevelopmentSmsService> logger,
        IHostEnvironment environment)
    {
        _logger = logger;
        _environment = environment;
    }

    public Task SendAsync(
        string phoneNumber,
        string message,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Prevent simulated SMS delivery outside development
        if (!_environment.IsDevelopment())
        {
            throw new InvalidOperationException(
                "Development SMS service cannot be used outside development.");
        }

        if (string.IsNullOrWhiteSpace(phoneNumber))
        {
            throw new ArgumentException(
                "Phone number is required.",
                nameof(phoneNumber));
        }

        if (string.IsNullOrWhiteSpace(message))
        {
            throw new ArgumentException(
                "SMS message is required.",
                nameof(message));
        }

        // Simulate SMS delivery in local development only
        _logger.LogWarning(
            "[DEVELOPMENT ONLY] Simulated SMS to {PhoneNumber}: {Message}",
            phoneNumber,
            message);

        return Task.CompletedTask;
    }
}