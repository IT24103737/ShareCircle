using ShareCircle.Domain.Enums;

namespace ShareCircle.Domain.Entities;

public class VerificationChallenge
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }

    public VerificationPurpose Purpose { get; set; }

    public string Destination { get; set; } = string.Empty;

    public string CodeHash { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime ExpiresAt { get; set; }

    public DateTime? ConsumedAt { get; set; }

    public DateTime? InvalidatedAt { get; set; }

    public int FailedAttempts { get; set; }

    public Guid ConcurrencyToken { get; set; } = Guid.NewGuid();
}