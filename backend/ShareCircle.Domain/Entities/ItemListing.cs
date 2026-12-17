using ShareCircle.Domain.Enums;

namespace ShareCircle.Domain.Entities;

public sealed class ItemListing
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public bool IsModerated { get; set; }
    public Guid OwnerId { get; init; }
    public Guid CategoryId { get; set; }
    public ItemCategory Category { get; set; } = null!;
    public ListingPhoto? Photo { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public ItemCondition Condition { get; set; }
    public ListingType ListingType { get; set; }
    public ListingStatus Status { get; set; } = ListingStatus.Available;
    public string City { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; set; }

    public void Archive(DateTimeOffset now)
    {
        Status = ListingStatus.Archived;
        UpdatedAt = now;
    }

    public void Restore(DateTimeOffset now)
    {
        Status = ListingStatus.Available;
        UpdatedAt = now;
    }
}
