using ShareCircle.Application.DTOs.Auth;

namespace ShareCircle.Application.Interfaces;

public interface IAuthService
{
    Task<RegisterResponse> RegisterAsync(
        RegisterRequest request);

    Task<RegisterResponse> ResumeOnboardingAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default);
}