using System.ComponentModel.DataAnnotations;

namespace ShareCircle.Application.DTOs.Auth;

public sealed class PasswordRecoveryRequest
{
    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; init; } = string.Empty;
}
