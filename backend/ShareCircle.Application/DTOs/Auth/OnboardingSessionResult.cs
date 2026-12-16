namespace ShareCircle.Application.DTOs.Auth;

public class OnboardingSessionResult
{
    public string Token { get; set; } = string.Empty;

    public DateTime ExpiresAt { get; set; }
}
