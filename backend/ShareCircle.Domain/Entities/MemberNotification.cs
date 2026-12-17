using ShareCircle.Domain.Enums;

namespace ShareCircle.Domain.Entities;

public sealed class MemberNotification
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid RecipientId { get; init; }
    public Guid ActorId { get; init; }
    public NotificationCategory Category { get; init; }
    public string Message { get; init; } = string.Empty;
    public string TargetPath { get; init; } = string.Empty;
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? SeenAt { get; set; }
    public DateTimeOffset? ReadAt { get; set; }
}
