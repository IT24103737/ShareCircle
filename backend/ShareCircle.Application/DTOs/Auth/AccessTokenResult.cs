namespace ShareCircle.Application.DTOs.Auth;

public sealed record AccessTokenResult(string Token, DateTimeOffset ExpiresAt);
