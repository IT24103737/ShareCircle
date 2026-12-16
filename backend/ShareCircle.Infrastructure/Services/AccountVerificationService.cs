using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ShareCircle.Application.DTOs.Verification;
using ShareCircle.Application.Interfaces;
using ShareCircle.Application.Settings;
using ShareCircle.Application.Templates;
using ShareCircle.Domain.Enums;
using ShareCircle.Infrastructure.Persistence;

namespace ShareCircle.Infrastructure.Services;

public class AccountVerificationService
    : IAccountVerificationService
{
    private readonly ApplicationDbContext _context;
    private readonly IVerificationChallengeService _challenges;
    private readonly IEmailService _emailService;
    private readonly ISmsService _smsService;
    private readonly OtpSettings _settings;
    private readonly ILogger<AccountVerificationService> _logger;

    public AccountVerificationService(
        ApplicationDbContext context,
        IVerificationChallengeService challenges,
        IEmailService emailService,
        ISmsService smsService,
        IOptions<OtpSettings> options,
        ILogger<AccountVerificationService> logger)
    {
        _context = context;
        _challenges = challenges;
        _emailService = emailService;
        _smsService = smsService;
        _settings = options.Value;
        _logger = logger;
    }

    public async Task<VerificationResponse> SendAsync(
        Guid userId,
        VerificationPurpose purpose,
        CancellationToken cancellationToken = default)
    {
        if (purpose != VerificationPurpose.EmailVerification &&
            purpose != VerificationPurpose.PhoneVerification)
        {
            return Failed("Unsupported verification purpose.");
        }

        var result = await _challenges.CreateChallengeAsync(
            userId,
            purpose,
            cancellationToken);

        if (!result.Succeeded)
        {
            return new VerificationResponse
            {
                Succeeded = false,
                Message = result.Message,
                RetryAfterSeconds = result.RetryAfterSeconds
            };
        }

        if (result.ChallengeId is null || result.Code is null)
        {
            return Failed("Unable to prepare verification code.");
        }

        var challenge = await _context.VerificationChallenges
            .AsNoTracking()
            .SingleAsync(
                item => item.Id == result.ChallengeId.Value &&
                        item.UserId == userId,
                cancellationToken);

        var user = await _context.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.Id == userId && item.IsActive,
                cancellationToken);

        if (user is null)
        {
            return Failed("Unable to send verification code.");
        }

        try
        {
            switch (purpose)
            {
                case VerificationPurpose.EmailVerification:

                    var emailBody = EmailTemplates.EmailVerification(
                        user.FirstName,
                        result.Code,
                        _settings.ExpirationMinutes);

                    await _emailService.SendAsync(
                        challenge.Destination,
                        "Verify your ShareCircle account",
                        emailBody,
                        cancellationToken);

                    break;

                case VerificationPurpose.PhoneVerification:

                    var smsBody = SmsTemplates.PhoneVerification(
                        result.Code,
                        _settings.ExpirationMinutes);

                    await _smsService.SendAsync(
                        challenge.Destination,
                        smsBody,
                        cancellationToken);

                    break;
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            // Never log OTP codes or private destinations.
            _logger.LogWarning(
                "Verification delivery failed for challenge {ChallengeId}",
                challenge.Id);

            var now = DateTime.UtcNow;
            var concurrencyToken = Guid.NewGuid();

            await _context.VerificationChallenges
                .Where(item =>
                    item.Id == challenge.Id &&
                    item.ConsumedAt == null &&
                    item.InvalidatedAt == null)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(
                        item => item.InvalidatedAt, now)
                    .SetProperty(
                        item => item.ConcurrencyToken,
                        concurrencyToken),
                    cancellationToken);

            return Failed(
                "Unable to deliver verification code. Please try again later.");
        }

        return new VerificationResponse
        {
            Succeeded = true,
            Message = "Verification code sent successfully.",
            ChallengeId = result.ChallengeId,
            ExpiresAt = result.ExpiresAt
        };
    }

    public async Task<VerificationResponse> VerifyAsync(
        Guid userId,
        VerificationPurpose purpose,
        VerifyOtpRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.ChallengeId == Guid.Empty)
        {
            return Failed("Invalid verification challenge.");
        }

        if (purpose != VerificationPurpose.EmailVerification &&
            purpose != VerificationPurpose.PhoneVerification)
        {
            return Failed("Unsupported verification purpose.");
        }

        var result = await _challenges.VerifyChallengeAsync(
            request.ChallengeId,
            userId,
            purpose,
            request.Code,
            cancellationToken);

        if (!result.Succeeded)
        {
            return Failed(result.Message);
        }

        var accountVerified = await _context.Users
            .AsNoTracking()
            .AnyAsync(
                user => user.Id == userId &&
                        user.IsActive &&
                        user.EmailConfirmed &&
                        user.PhoneNumberConfirmed,
                cancellationToken);

        return new VerificationResponse
        {
            Succeeded = true,
            Message = accountVerified
                ? "Account verification completed successfully."
                : result.Message,
            AccountVerified = accountVerified
        };
    }

    private static VerificationResponse Failed(string message)
    {
        return new VerificationResponse
        {
            Succeeded = false,
            Message = message
        };
    }
}
