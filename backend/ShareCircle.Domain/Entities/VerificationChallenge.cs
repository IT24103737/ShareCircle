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

    // Check whether the OTP has expired
    public bool IsExpired(DateTime utcNow)
    {
        return utcNow >= ExpiresAt;
    }

    // Check whether the OTP has already been used
    public bool IsConsumed()
    {
        return ConsumedAt.HasValue;
    }

    // Check whether the OTP has been invalidated
    public bool IsInvalidated()
    {
        return InvalidatedAt.HasValue;
    }

    // Check whether the maximum attempts have been reached
    public bool HasReachedAttemptLimit(int maxAttempts)
    {
        return FailedAttempts >= maxAttempts;
    }

    // Check whether the OTP is still eligible for verification
    public bool CanVerify(DateTime utcNow, int maxAttempts)
    {
        return !IsExpired(utcNow)
            && !IsConsumed()
            && !IsInvalidated()
            && !HasReachedAttemptLimit(maxAttempts);
    }
}