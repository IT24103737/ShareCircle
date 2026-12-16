namespace ShareCircle.Application.DTOs.Auth;

public sealed record PasswordResetResult(
    bool Succeeded,
    string Message,
    IReadOnlyList<string>? Errors = null);
