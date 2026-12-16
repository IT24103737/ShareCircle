namespace ShareCircle.Application.DTOs.Auth;

public sealed class LoginResponse
{
    public bool Succeeded { get; init; }
    public required string Message { get; init; }
    public bool EmailVerificationRequired { get; init; }
    public bool PhoneVerificationRequired { get; init; }
    public string? AccessToken { get; init; }
    public DateTimeOffset? AccessTokenExpiresAt { get; init; }
    public string? RefreshToken { get; init; }
    public DateTimeOffset? RefreshTokenExpiresAt { get; init; }
}
