namespace ShareCircle.Application.DTOs.Verification;

public class VerificationResponse
{
    public bool Succeeded { get; set; }

    public string Message { get; set; } = string.Empty;

    public Guid? ChallengeId { get; set; }

    public DateTime? ExpiresAt { get; set; }

    public int? RetryAfterSeconds { get; set; }

    public bool AccountVerified { get; set; }
}
