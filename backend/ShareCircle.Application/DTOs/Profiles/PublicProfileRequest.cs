using System.ComponentModel.DataAnnotations;

namespace ShareCircle.Application.DTOs.Profiles;

public sealed class PublicProfileRequest
{
    [StringLength(80)]
    public string? DisplayName { get; init; }

    [StringLength(500)]
    public string? Bio { get; init; }

    [StringLength(100)]
    public string? City { get; init; }
}
