namespace ShareCircle.Application.DTOs.Messages;

public sealed record StartMessageThreadRequest(Guid ListingId);
public sealed record SendDirectMessageRequest(string Body);

public sealed record MessageThreadSummary(
    Guid Id,
    Guid ListingId,
    string ListingTitle,
    Guid OtherMemberId,
    string OtherMemberName,
    DateTimeOffset UpdatedAt,
    string? LastMessagePreview);

public sealed record MessageThreadPage(
    IReadOnlyList<MessageThreadSummary> Items, int Page, int PageSize, int TotalCount);

public sealed record DirectMessageResponse(Guid Id, Guid SenderId, string Body, DateTimeOffset CreatedAt);

public sealed record DirectMessagePage(
    MessageThreadSummary Thread,
    IReadOnlyList<DirectMessageResponse> Items,
    int Page,
    int PageSize,
    int TotalCount);

public enum MessageWriteStatus { Saved, Invalid, NotFound, Conflict, RateLimited }
public sealed record ThreadWriteResult(MessageWriteStatus Status, MessageThreadSummary? Thread = null);
public sealed record MessageWriteResult(MessageWriteStatus Status, DirectMessageResponse? Message = null);
