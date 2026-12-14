namespace ShareCircle.Application.DTOs.Auth;

public class RegisterResponse
{
    public bool Succeeded { get; set; }

    public string Message { get; set; } = string.Empty;

    public Guid? UserId { get; set; }

    public string? Email { get; set; }

    public bool EmailVerificationRequired { get; set; }

    public bool PhoneVerificationRequired { get; set; }

    public string? OnboardingToken { get; set; }

    public DateTime? OnboardingExpiresAt { get; set; }

    public IEnumerable<string> Errors { get; set; }
        = Array.Empty<string>();
}