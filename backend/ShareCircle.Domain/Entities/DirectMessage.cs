namespace ShareCircle.Domain.Entities;

public sealed class DirectMessage
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid ThreadId { get; init; }
    public MessageThread Thread { get; set; } = null!;
    public Guid SenderId { get; init; }
    public string Body { get; init; } = string.Empty;
    public DateTimeOffset CreatedAt { get; init; }
}
