namespace ShareCircle.Domain.Entities;

public sealed class ModerationAction
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid ActorId { get; init; }
    public Guid TargetId { get; init; }
    public string TargetType { get; init; } = string.Empty;
    public string Action { get; init; } = string.Empty;
    public string Reason { get; init; } = string.Empty;
    public DateTimeOffset CreatedAt { get; init; }
}
