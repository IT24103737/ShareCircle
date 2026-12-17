using ShareCircle.Application.DTOs.Notifications;
using ShareCircle.Domain.Enums;

namespace ShareCircle.Application.Interfaces;

public interface IMemberNotificationService
{
    Task<NotificationSnapshot> GetAsync(Guid recipientId, CancellationToken cancellationToken);
    Task MarkSeenAsync(Guid recipientId, IReadOnlyList<Guid> ids, CancellationToken cancellationToken);
    Task MarkCategoryReadAsync(Guid recipientId, NotificationCategory category, CancellationToken cancellationToken);
}
