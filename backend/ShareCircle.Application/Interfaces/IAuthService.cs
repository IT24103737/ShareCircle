using ShareCircle.Application.DTOs.Auth;

namespace ShareCircle.Application.Interfaces;

public interface IAuthService
{
    Task<RegisterResponse> RegisterAsync(
        RegisterRequest request);

    Task<LoginResponse> LoginAsync(LoginRequest request);

    Task<RegisterResponse> ResumeOnboardingAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default);
}
