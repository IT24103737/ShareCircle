using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ShareCircle.Application.DTOs.Verification;
using ShareCircle.Application.Interfaces;
using ShareCircle.Application.Settings;
using ShareCircle.Domain.Entities;
using ShareCircle.Domain.Enums;
using ShareCircle.Infrastructure.Persistence;

namespace ShareCircle.Infrastructure.Services;

public class VerificationChallengeService
    : IVerificationChallengeService
{
    private readonly ApplicationDbContext _context;
    private readonly IOtpService _otpService;
    private readonly OtpSettings _settings;

    public VerificationChallengeService(
        ApplicationDbContext context,
        IOtpService otpService,
        IOptions<OtpSettings> options)
    {
        _context = context;
        _otpService = otpService;
        _settings = options.Value;

        if (_settings.ExpirationMinutes <= 0 ||
            _settings.MaxAttempts <= 0 ||
            _settings.ResendCooldownSeconds <= 0)
        {
            throw new InvalidOperationException(
                "Invalid OTP security configuration.");
        }
    }

    // Generate and store a new OTP challenge
    public async Task<CreateChallengeResult> CreateChallengeAsync(
        Guid userId,
        VerificationPurpose purpose,
        CancellationToken cancellationToken = default)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        try
        {
            var now = DateTime.UtcNow;

            var user = await _context.Users
                .SingleOrDefaultAsync(
                    user => user.Id == userId,
                    cancellationToken);

            if (user is null || !user.IsActive)
            {
                return new CreateChallengeResult
                {
                    Succeeded = false,
                    Message = "Unable to create verification challenge."
                };
            }

            // Retrieve the registered destination
            string? destination = purpose switch
            {
                VerificationPurpose.EmailVerification
                    when !user.EmailConfirmed
                    => user.Email,

                VerificationPurpose.PhoneVerification
                    when user.EmailConfirmed &&
                         !user.PhoneNumberConfirmed
                    => user.PhoneNumber,

                _ => null
            };

            if (string.IsNullOrWhiteSpace(destination))
            {
                return new CreateChallengeResult
                {
                    Succeeded = false,
                    Message = "Unable to create verification challenge."
                };
            }

            // Retrieve the most recent challenge
            var latestChallenge =
                await _context.VerificationChallenges
                    .Where(challenge =>
                        challenge.UserId == userId &&
                        challenge.Purpose == purpose)
                    .OrderByDescending(challenge =>
                        challenge.CreatedAt)
                    .FirstOrDefaultAsync(cancellationToken);

            // Enforce the resend cooldown
            if (latestChallenge is not null)
            {
                var nextAllowedTime =
                    latestChallenge.CreatedAt.AddSeconds(
                        _settings.ResendCooldownSeconds);

                if (now < nextAllowedTime)
                {
                    return new CreateChallengeResult
                    {
                        Succeeded = false,
                        Message = "Please wait before requesting another OTP.",
                        RetryAfterSeconds = (int)Math.Ceiling(
                            (nextAllowedTime - now).TotalSeconds)
                    };
                }
            }

            // Limit challenge creation to five per hour
            var recentChallengeCount =
                await _context.VerificationChallenges
                    .CountAsync(challenge =>
                        challenge.UserId == userId &&
                        challenge.Purpose == purpose &&
                        challenge.CreatedAt > now.AddHours(-1),
                        cancellationToken);

            if (recentChallengeCount >= 5)
            {
                return new CreateChallengeResult
                {
                    Succeeded = false,
                    Message = "Too many verification requests. Please try again later."
                };
            }

            // Invalidate previous outstanding challenges
            var previousChallenges =
                await _context.VerificationChallenges
                    .Where(challenge =>
                        challenge.UserId == userId &&
                        challenge.Purpose == purpose &&
                        challenge.ConsumedAt == null &&
                        challenge.InvalidatedAt == null)
                    .ToListAsync(cancellationToken);

            foreach (var previousChallenge in previousChallenges)
            {
                previousChallenge.InvalidatedAt = now;
                previousChallenge.ConcurrencyToken = Guid.NewGuid();
            }

            await _context.SaveChangesAsync(cancellationToken);

            // Generate a new verification challenge
            var challenge = new VerificationChallenge
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                Purpose = purpose,
                Destination = destination,
                CreatedAt = now,
                ExpiresAt = now.AddMinutes(
                    _settings.ExpirationMinutes),
                FailedAttempts = 0
            };

            var code = _otpService.GenerateCode();

            challenge.CodeHash =
                _otpService.HashCode(challenge, code);

            _context.VerificationChallenges.Add(challenge);

            await _context.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return new CreateChallengeResult
            {
                Succeeded = true,
                Message = "Verification challenge created.",
                ChallengeId = challenge.Id,
                ExpiresAt = challenge.ExpiresAt,
                Code = code
            };
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(cancellationToken);
            _context.ChangeTracker.Clear();

            return new CreateChallengeResult
            {
                Succeeded = false,
                Message = "Unable to create verification challenge. Please try again."
            };
        }
        catch (Npgsql.PostgresException exception)
            when (exception.SqlState == "40001" ||
                  exception.SqlState == "40P01")
        {
            await transaction.RollbackAsync(cancellationToken);
            _context.ChangeTracker.Clear();

            return new CreateChallengeResult
            {
                Succeeded = false,
                Message = "Please try again."
            };
        }
    }

    // Verify an OTP and update the account
    public async Task<VerifyChallengeResult> VerifyChallengeAsync(
        Guid challengeId,
        Guid userId,
        VerificationPurpose purpose,
        string code,
        CancellationToken cancellationToken = default)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        try
        {
            var now = DateTime.UtcNow;

            var challenge =
                await _context.VerificationChallenges
                    .SingleOrDefaultAsync(challenge =>
                        challenge.Id == challengeId &&
                        challenge.UserId == userId &&
                        challenge.Purpose == purpose,
                        cancellationToken);

            if (challenge is null ||
                !challenge.CanVerify(now, _settings.MaxAttempts))
            {
                return VerificationFailed();
            }

            var user = await _context.Users
                .SingleOrDefaultAsync(
                    user => user.Id == userId,
                    cancellationToken);

            if (user is null || !user.IsActive)
            {
                return VerificationFailed();
            }

            // Ensure the registered destination has not changed
            string? currentDestination = purpose switch
            {
                VerificationPurpose.EmailVerification
                    when !user.EmailConfirmed
                    => user.Email,

                VerificationPurpose.PhoneVerification
                    when user.EmailConfirmed &&
                         !user.PhoneNumberConfirmed
                    => user.PhoneNumber,

                _ => null
            };

            if (string.IsNullOrWhiteSpace(currentDestination) ||
                currentDestination != challenge.Destination)
            {
                return VerificationFailed();
            }

            // Verify the submitted OTP
            if (!_otpService.VerifyCode(challenge, code))
            {
                challenge.FailedAttempts++;

                challenge.ConcurrencyToken = Guid.NewGuid();

                if (challenge.HasReachedAttemptLimit(
                    _settings.MaxAttempts))
                {
                    challenge.InvalidatedAt = now;
                }

                await _context.SaveChangesAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);

                return VerificationFailed();
            }

            // Mark the OTP as consumed
            challenge.ConsumedAt = now;
            challenge.ConcurrencyToken = Guid.NewGuid();

            // Update the appropriate verification status
            switch (purpose)
            {
                case VerificationPurpose.EmailVerification:
                    user.EmailConfirmed = true;
                    break;

                case VerificationPurpose.PhoneVerification:
                    user.PhoneNumberConfirmed = true;
                    break;

                default:
                    return VerificationFailed();
            }

            user.UpdatedAt = now;
            user.ConcurrencyStamp = Guid.NewGuid().ToString();

            // Save verification and account changes together
            await _context.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return new VerifyChallengeResult
            {
                Succeeded = true,
                Message = "Verification successful."
            };
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(cancellationToken);
            _context.ChangeTracker.Clear();

            return VerificationFailed();
        }
        catch (Npgsql.PostgresException exception)
            when (exception.SqlState == "40001" ||
                  exception.SqlState == "40P01")
        {
            await transaction.RollbackAsync(cancellationToken);
            _context.ChangeTracker.Clear();

            return VerificationFailed();
        }
    }

    private static VerifyChallengeResult VerificationFailed()
    {
        return new VerifyChallengeResult
        {
            Succeeded = false,
            Message = "Invalid or expired verification code."
        };
    }
}