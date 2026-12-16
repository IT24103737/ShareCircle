namespace ShareCircle.Domain.Entities;

public class OnboardingSession
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }

    public string TokenHash { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime ExpiresAt { get; set; }

    public DateTime? RevokedAt { get; set; }

    public Guid ConcurrencyToken { get; set; } = Guid.NewGuid();

    public bool IsActive(DateTime utcNow)
    {
        return RevokedAt is null && utcNow < ExpiresAt;
    }
}
