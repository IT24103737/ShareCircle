using System.ComponentModel.DataAnnotations;

namespace ShareCircle.Application.DTOs.Verification;

public class VerifyOtpRequest
{
    [Required]
    public Guid ChallengeId { get; set; }

    [Required]
    [RegularExpression(@"^[0-9]{6}$",
        ErrorMessage = "Verification code must contain six digits.")]
    public string Code { get; set; } = string.Empty;
}
