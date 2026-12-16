using Microsoft.AspNetCore.Identity;

namespace ShareCircle.Infrastructure.Identity;

public class ApplicationUser : IdentityUser<Guid>
{
    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public bool IsActive { get; set; } = true;

    public string? PublicDisplayName { get; set; }

    public string? PublicBio { get; set; }

    public string? PublicCity { get; set; }
}
