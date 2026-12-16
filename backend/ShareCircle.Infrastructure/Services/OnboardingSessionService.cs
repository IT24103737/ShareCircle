using System.Data;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ShareCircle.Application.DTOs.Auth;
using ShareCircle.Application.Interfaces;
using ShareCircle.Application.Settings;
using ShareCircle.Domain.Entities;
using ShareCircle.Infrastructure.Persistence;

namespace ShareCircle.Infrastructure.Services;

public class OnboardingSessionService : IOnboardingSessionService
{
    private readonly ApplicationDbContext _context;
    private readonly OnboardingSettings _settings;

    public OnboardingSessionService(
        ApplicationDbContext context,
        IOptions<OnboardingSettings> options)
    {
        _context = context;
        _settings = options.Value;

        if (_settings.ExpirationMinutes <= 0)
        {
            throw new InvalidOperationException(
                "Invalid onboarding session configuration.");
        }
    }

    public async Task<OnboardingSessionResult> CreateAsync(
        Guid userId,
        string? expectedSecurityStamp,
        CancellationToken cancellationToken = default)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        var now = DateTime.UtcNow;

        var user = await _context.LockUserAsync(userId, cancellationToken);

        if (user is null || !user.IsActive ||
            user.SecurityStamp != expectedSecurityStamp ||
            (user.EmailConfirmed && user.PhoneNumberConfirmed))
        {
            throw new InvalidOperationException(
                "Unable to create onboarding session.");
        }

        var existingSessions = await _context.OnboardingSessions
            .Where(session =>
                session.UserId == userId &&
                session.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var existingSession in existingSessions)
        {
            existingSession.RevokedAt = now;
            existingSession.ConcurrencyToken = Guid.NewGuid();
        }

        await _context.SaveChangesAsync(cancellationToken);

        var token = Convert.ToHexString(
            RandomNumberGenerator.GetBytes(32));

        var session = new OnboardingSession
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            TokenHash = HashToken(token),
            CreatedAt = now,
            ExpiresAt = now.AddMinutes(
                _settings.ExpirationMinutes)
        };

        _context.OnboardingSessions.Add(session);

        await _context.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return new OnboardingSessionResult
        {
            Token = token,
            ExpiresAt = session.ExpiresAt
        };
    }

    public async Task<Guid?> ValidateAsync(
        string token,
        CancellationToken cancellationToken = default)
    {
        if (!IsValidTokenFormat(token))
        {
            return null;
        }

        var hash = HashToken(token);
        var now = DateTime.UtcNow;

        var session = await _context.OnboardingSessions
            .AsNoTracking()
            .SingleOrDefaultAsync(
                session =>
                    session.TokenHash == hash &&
                    session.RevokedAt == null &&
                    session.ExpiresAt > now,
                cancellationToken);

        if (session is null)
        {
            return null;
        }

        var user = await _context.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(
                user => user.Id == session.UserId,
                cancellationToken);

        if (user is null || !user.IsActive ||
            (user.EmailConfirmed && user.PhoneNumberConfirmed))
        {
            return null;
        }

        return session.UserId;
    }

    public async Task RevokeAsync(
        string token,
        CancellationToken cancellationToken = default)
    {
        if (!IsValidTokenFormat(token))
        {
            return;
        }

        var hash = HashToken(token);

        var now = DateTime.UtcNow;
        var concurrencyToken = Guid.NewGuid();

        await _context.OnboardingSessions
            .Where(session =>
                session.TokenHash == hash &&
                session.RevokedAt == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(session => session.RevokedAt, now)
                .SetProperty(session => session.ConcurrencyToken,
                    concurrencyToken),
                cancellationToken);
    }

    private static bool IsValidTokenFormat(string token)
    {
        return !string.IsNullOrWhiteSpace(token) &&
               token.Length == 64 &&
               token.All(Uri.IsHexDigit);
    }

    private static string HashToken(string token)
    {
        var bytes = Encoding.UTF8.GetBytes(token);

        return Convert.ToHexString(
            SHA256.HashData(bytes));
    }
}
