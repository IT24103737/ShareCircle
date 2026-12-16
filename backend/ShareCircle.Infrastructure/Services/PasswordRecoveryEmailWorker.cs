using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ShareCircle.Application.Interfaces;
using ShareCircle.Application.Templates;
using ShareCircle.Infrastructure.Identity;

namespace ShareCircle.Infrastructure.Services;

internal sealed class PasswordRecoveryEmailWorker(
    PasswordRecoveryEmailQueue queue,
    IServiceScopeFactory scopeFactory,
    IOptions<PasswordRecoveryTokenOptions> tokenOptions,
    ILogger<PasswordRecoveryEmailWorker> logger) : BackgroundService
{
    private readonly PartitionedRateLimiter<Guid> _sendLimiter = PartitionedRateLimiter.Create<Guid, Guid>(
        userId => RateLimitPartition.GetFixedWindowLimiter(userId, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 1,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var email in queue.ReadAllAsync(stoppingToken))
        {
            try
            {
                await SendResetEmailAsync(email, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                // Email provider exceptions can contain recipient details.
                logger.LogWarning("Password recovery email processing failed ({ExceptionType}).", exception.GetType().Name);
            }
        }
    }

    public override void Dispose()
    {
        base.Dispose();
        _sendLimiter.Dispose();
    }

    private async Task SendResetEmailAsync(string email, CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.FindByEmailAsync(email);
        if (user?.Email is null || !user.IsActive || !user.EmailConfirmed)
        {
            return;
        }

        using var lease = _sendLimiter.AttemptAcquire(user.Id);
        if (!lease.IsAcquired)
        {
            return;
        }

        var token = await userManager.GeneratePasswordResetTokenAsync(user);
        var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
        var expirationMinutes = (int)Math.Ceiling(tokenOptions.Value.TokenLifespan.TotalMinutes);
        var body = EmailTemplates.PasswordRecovery(user.FirstName, code, expirationMinutes);
        var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();
        await emailService.SendAsync(user.Email, "Reset your ShareCircle password", body, cancellationToken);
    }
}
