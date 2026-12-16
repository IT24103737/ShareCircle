namespace ShareCircle.Application.DTOs.Verification;

public class VerifyChallengeResult
{
    public bool Succeeded { get; set; }

    public string Message { get; set; } = string.Empty;
}