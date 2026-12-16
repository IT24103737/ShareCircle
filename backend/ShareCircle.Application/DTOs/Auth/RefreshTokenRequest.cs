using System.ComponentModel.DataAnnotations;

namespace ShareCircle.Application.DTOs.Auth;

public sealed class RefreshTokenRequest
{
    [Required]
    [StringLength(128)]
    public string RefreshToken { get; init; } = string.Empty;
}
