namespace ShareCircle.Domain.Entities;

public sealed class WishlistEntry
{
    public Guid UserId { get; init; }
    public Guid ListingId { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}
