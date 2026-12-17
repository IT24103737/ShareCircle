namespace ShareCircle.Domain.Entities;

public sealed class MemberReview
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid ReviewerId { get; init; }
    public Guid ReviewedUserId { get; init; }
    public string TransactionType { get; init; } = string.Empty;
    public Guid TransactionId { get; init; }
    public byte Rating { get; init; }
    public string? Comment { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}
