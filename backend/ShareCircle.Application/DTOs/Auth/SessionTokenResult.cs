namespace ShareCircle.Application.DTOs.Auth;

public sealed record SessionTokenResult(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt);
