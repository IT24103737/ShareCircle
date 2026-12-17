using Microsoft.EntityFrameworkCore;
using ShareCircle.Application.DTOs.Notifications;
using ShareCircle.Application.Interfaces;
using ShareCircle.Domain.Enums;
using ShareCircle.Infrastructure.Persistence;

namespace ShareCircle.Infrastructure.Services;

internal sealed class MemberNotificationService(ApplicationDbContext context) : IMemberNotificationService
{
    public async Task<NotificationSnapshot> GetAsync(Guid recipientId, CancellationToken cancellationToken)
    {
        var unread = context.MemberNotifications.AsNoTracking().Where(item =>
            item.RecipientId == recipientId && item.ReadAt == null);
        var counts = await unread.GroupBy(item => item.Category)
            .Select(group => new { Category = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);
        var items = await unread.OrderByDescending(item => item.CreatedAt).ThenByDescending(item => item.Id)
            .Take(50).Select(item => new MemberNotificationResponse(
                item.Id, item.Category, item.Message, item.TargetPath, item.CreatedAt, item.SeenAt != null))
            .ToListAsync(cancellationToken);
        int Count(NotificationCategory category) => counts.SingleOrDefault(group => group.Category == category)?.Count ?? 0;
        return new NotificationSnapshot(Count(NotificationCategory.Borrowing),
            Count(NotificationCategory.Donations), Count(NotificationCategory.Exchanges),
            Count(NotificationCategory.Messages), items);
    }

    public async Task MarkSeenAsync(Guid recipientId, IReadOnlyList<Guid> ids, CancellationToken cancellationToken)
    {
        if (ids.Count == 0) return;
        var now = DateTimeOffset.UtcNow;
        await context.MemberNotifications.Where(item => item.RecipientId == recipientId &&
            ids.Contains(item.Id) && item.SeenAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.SeenAt, now), cancellationToken);
    }

    public async Task MarkCategoryReadAsync(Guid recipientId, NotificationCategory category,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        await context.MemberNotifications.Where(item => item.RecipientId == recipientId &&
            item.Category == category && item.ReadAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.ReadAt, now)
                .SetProperty(item => item.SeenAt, item => item.SeenAt ?? now), cancellationToken);
    }
}
