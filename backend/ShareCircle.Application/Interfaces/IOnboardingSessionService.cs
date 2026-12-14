using ShareCircle.Application.DTOs.Auth;

namespace ShareCircle.Application.Interfaces;

public interface IOnboardingSessionService
{
    Task<OnboardingSessionResult> CreateAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<Guid?> ValidateAsync(
        string token,
        CancellationToken cancellationToken = default);

    Task RevokeAsync(
        string token,
        CancellationToken cancellationToken = default);
}
