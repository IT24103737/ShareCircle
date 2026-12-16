using System.Data;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ShareCircle.Application.DTOs.Auth;
using ShareCircle.Application.Interfaces;
using ShareCircle.Application.Settings;
using ShareCircle.Domain.Entities;
using ShareCircle.Infrastructure.Identity;
using ShareCircle.Infrastructure.Persistence;

namespace ShareCircle.Infrastructure.Services;

public sealed class RefreshSessionService(
    ApplicationDbContext context,
    UserManager<ApplicationUser> userManager,
    IJwtTokenService jwtTokens,
    IOptions<JwtSettings> jwtOptions,
    ILogger<RefreshSessionService> logger) : IRefreshSessionService
{
    public async Task<SessionTokenResult> CreateAsync(
        Guid userId,
        string email,
        IEnumerable<string> roles,
        CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.FromUnixTimeMilliseconds(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        var session = new RefreshSession
        {
            UserId = userId,
            CreatedAt = now,
            ExpiresAt = now.AddDays(jwtOptions.Value.RefreshTokenExpirationDays)
        };

        context.RefreshSessions.Add(session);
        var tokens = IssueTokens(session, email, roles, now);
        await context.SaveChangesAsync(cancellationToken);
        return tokens;
    }

    public async Task<SessionTokenResult?> RotateAsync(
        string refreshToken,
        CancellationToken cancellationToken = default)
    {
        var tokenHash = HashToken(refreshToken);
        await using var transaction = await context.Database.BeginTransactionAsync(
            IsolationLevel.ReadCommitted, cancellationToken);

        // Lock the session before reading token state so refresh and logout serialize across API instances.
        var sessions = await context.RefreshSessions
            .FromSql($"""
                SELECT * FROM "RefreshSessions"
                WHERE "Id" = (SELECT "SessionId" FROM "RefreshTokens" WHERE "TokenHash" = {tokenHash})
                FOR UPDATE
                """)
            .ToListAsync(cancellationToken);

        var session = sessions.SingleOrDefault();
        var now = DateTimeOffset.UtcNow;
        if (session is null || !session.IsActive(now))
        {
            return null;
        }

        var token = await context.RefreshTokens.SingleAsync(
            token => token.TokenHash == tokenHash, cancellationToken);
        var reuseDetected = token.ConsumedAt is not null;
        var user = reuseDetected ? null : await userManager.FindByIdAsync(session.UserId.ToString());

        SessionTokenResult? result = null;
        if (user?.Email is null || !user.IsActive || !user.EmailConfirmed || !user.PhoneNumberConfirmed)
        {
            session.RevokedAt = now;
        }
        else
        {
            var roles = await userManager.GetRolesAsync(user);
            token.ConsumedAt = now;

            // Clear the unique index slot before inserting the successor in the same transaction.
            await context.SaveChangesAsync(cancellationToken);
            result = IssueTokens(session, user.Email, roles, now);
        }

        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        if (reuseDetected)
        {
            logger.LogWarning("Refresh token reuse revoked session {SessionId}.", session.Id);
        }

        return result;
    }

    public async Task RevokeAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        var tokenHash = HashToken(refreshToken);
        var now = DateTimeOffset.UtcNow;

        await context.RefreshSessions
            .Where(session => session.RevokedAt == null && context.RefreshTokens.Any(token =>
                token.SessionId == session.Id && token.TokenHash == tokenHash))
            .ExecuteUpdateAsync(setters => setters.SetProperty(session => session.RevokedAt, now), cancellationToken);
    }

    public Task<bool> IsActiveAsync(Guid sessionId, Guid userId, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        return context.RefreshSessions.AnyAsync(session =>
            session.Id == sessionId && session.UserId == userId &&
            session.RevokedAt == null && session.ExpiresAt > now, cancellationToken);
    }

    private SessionTokenResult IssueTokens(
        RefreshSession session,
        string email,
        IEnumerable<string> roles,
        DateTimeOffset now)
    {
        var refreshToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        context.RefreshTokens.Add(new RefreshToken
        {
            SessionId = session.Id,
            TokenHash = HashToken(refreshToken),
            CreatedAt = now
        });

        var accessToken = jwtTokens.CreateAccessToken(session.UserId, session.Id, session.ExpiresAt, email, roles);
        return new SessionTokenResult(accessToken.Token, accessToken.ExpiresAt, refreshToken, session.ExpiresAt);
    }

    private static string HashToken(string token)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }
}
