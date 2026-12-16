using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using ShareCircle.Application.DTOs.Auth;
using ShareCircle.Application.Interfaces;
using ShareCircle.Infrastructure.Identity;
using ShareCircle.Infrastructure.Persistence;

namespace ShareCircle.Infrastructure.Services;

internal sealed class PasswordRecoveryService(
    PasswordRecoveryEmailQueue emailQueue,
    UserManager<ApplicationUser> userManager,
    ApplicationDbContext context) : IPasswordRecoveryService
{
    public bool TryRequestReset(string email) => emailQueue.TryEnqueue(email.Trim());

    public async Task<PasswordResetResult> ResetAsync(
        PasswordResetRequest request,
        CancellationToken cancellationToken = default)
    {
        string token;
        try
        {
            token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(request.Token));
        }
        catch (FormatException)
        {
            return InvalidToken();
        }

        var email = request.Email.Trim();
        var user = await userManager.FindByEmailAsync(email);
        var tokenMatches = await userManager.VerifyUserTokenAsync(
            user ?? new ApplicationUser(),
            PasswordRecoveryTokenOptions.ProviderName,
            UserManager<ApplicationUser>.ResetPasswordTokenPurpose,
            token);
        if (!tokenMatches || user is null)
        {
            return InvalidToken();
        }

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        if (await context.LockUserAsync(user.Id, cancellationToken) is null)
        {
            return InvalidToken();
        }

        // Identity rechecks the token against the current stamp after the account is locked.
        await context.Entry(user).ReloadAsync(cancellationToken);
        if (!user.IsActive || !user.EmailConfirmed || user.NormalizedEmail != userManager.NormalizeEmail(email))
        {
            return InvalidToken();
        }

        user.AccessFailedCount = 0;
        user.LockoutEnd = null;
        var result = await userManager.ResetPasswordAsync(user, token, request.NewPassword);
        if (!result.Succeeded)
        {
            var errors = result.Errors.ToArray();
            return errors.Length > 0 && errors.All(error => error.Code.StartsWith("Password", StringComparison.Ordinal))
                ? new PasswordResetResult(false, "The new password does not meet the password requirements.",
                    errors.Select(error => error.Description).ToArray())
                : InvalidToken();
        }

        var now = DateTimeOffset.UtcNow;
        var onboardingConcurrencyToken = Guid.NewGuid();
        await context.RefreshSessions
            .Where(session => session.UserId == user.Id && session.RevokedAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(session => session.RevokedAt, now), cancellationToken);

        await context.OnboardingSessions
            .Where(session => session.UserId == user.Id && session.RevokedAt == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(session => session.RevokedAt, now.UtcDateTime)
                .SetProperty(session => session.ConcurrencyToken, onboardingConcurrencyToken), cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        return new PasswordResetResult(true, "Password reset successful.");
    }

    private static PasswordResetResult InvalidToken() => new(false, "Invalid or expired password reset code.");
}
