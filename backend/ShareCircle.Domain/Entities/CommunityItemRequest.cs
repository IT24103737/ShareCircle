namespace ShareCircle.Domain.Entities;

public sealed class CommunityItemRequest
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid RequesterId { get; init; }
    public Guid CategoryId { get; init; }
    public ItemCategory Category { get; set; } = null!;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public bool IsClosed { get; set; }
    public bool IsModerated { get; set; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; set; }
}
