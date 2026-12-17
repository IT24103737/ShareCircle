namespace ShareCircle.Domain.Entities;

public sealed class MessageThread
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid ListingId { get; init; }
    public ItemListing Listing { get; set; } = null!;
    public Guid OwnerId { get; init; }
    public Guid ParticipantId { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; set; }
}
