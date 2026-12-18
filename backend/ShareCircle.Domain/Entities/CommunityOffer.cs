namespace ShareCircle.Domain.Entities;

public sealed class CommunityOffer
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid RequestId { get; init; }
    public CommunityItemRequest Request { get; set; } = null!;
    public Guid ListingId { get; init; }
    public ItemListing Listing { get; set; } = null!;
    public Guid OffererId { get; init; }
    public Guid ThreadId { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? WithdrawnAt { get; set; }
}
