using System.ComponentModel.DataAnnotations;

namespace ShareCircle.Application.DTOs.Auth;

public class RegisterRequest
{
    [Required]
    [StringLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(16)]
    [RegularExpression(
        @"^\+[1-9][0-9]{7,14}$",
        ErrorMessage = "Enter a valid international phone number with country code.")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required]
    [StringLength(128, MinimumLength = 8)]
    public string Password { get; set; } = string.Empty;

    [Required]
    [Compare(nameof(Password))]
    public string ConfirmPassword { get; set; } = string.Empty;
}