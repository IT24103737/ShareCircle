using System.Text.Json.Serialization;

namespace ShareCircle.Application.DTOs.Verification;

public class CreateChallengeResult
{
    public bool Succeeded { get; set; }

    public string Message { get; set; } = string.Empty;

    public Guid? ChallengeId { get; set; }

    public DateTime? ExpiresAt { get; set; }

    public int? RetryAfterSeconds { get; set; }

    // Internal delivery only - never return OTP through the API
    [JsonIgnore]
    public string? Code { get; set; }
}