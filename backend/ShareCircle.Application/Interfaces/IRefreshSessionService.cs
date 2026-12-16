using ShareCircle.Application.DTOs.Auth;

namespace ShareCircle.Application.Interfaces;

public interface IRefreshSessionService
{
    Task<SessionTokenResult> CreateAsync(
        Guid userId,
        string email,
        IEnumerable<string> roles,
        CancellationToken cancellationToken = default);

    Task<SessionTokenResult?> RotateAsync(
        string refreshToken,
        CancellationToken cancellationToken = default);

    Task RevokeAsync(string refreshToken, CancellationToken cancellationToken = default);

    Task<bool> IsActiveAsync(
        Guid sessionId,
        Guid userId,
        CancellationToken cancellationToken = default);
}
