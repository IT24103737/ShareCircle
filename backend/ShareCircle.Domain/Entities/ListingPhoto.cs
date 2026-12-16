namespace ShareCircle.Domain.Entities;

public sealed class ListingPhoto
{
    public Guid ListingId { get; init; }
    public byte[] Content { get; set; } = [];
    public DateTimeOffset UpdatedAt { get; set; }
}
