using System.Text.Json.Serialization;
using ShareCircle.Domain.Enums;

namespace ShareCircle.Application.DTOs.Notifications;

public sealed record MemberNotificationResponse(
    Guid Id,
    [property: JsonConverter(typeof(JsonStringEnumConverter<NotificationCategory>))]
    NotificationCategory Category,
    string Message,
    string TargetPath,
    DateTimeOffset CreatedAt,
    bool Seen);

public sealed record NotificationSnapshot(
    int BorrowingUnread,
    int DonationsUnread,
    int ExchangesUnread,
    int MessagesUnread,
    IReadOnlyList<MemberNotificationResponse> Items);

public sealed record MarkNotificationsSeenRequest(IReadOnlyList<Guid> Ids);
