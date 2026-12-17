using Microsoft.EntityFrameworkCore;
using ShareCircle.Domain.Entities;
using ShareCircle.Domain.Enums;
using ShareCircle.Infrastructure.Persistence;

namespace ShareCircle.Infrastructure.Services;

internal static class NotificationWriter
{
    public static async Task AddAsync(ApplicationDbContext context, Guid recipientId, Guid actorId,
        NotificationCategory category, string action, CancellationToken cancellationToken)
    {
        if (recipientId == actorId) return;
        var displayName = await context.Users.AsNoTracking().Where(user => user.Id == actorId)
            .Select(user => user.PublicDisplayName).SingleOrDefaultAsync(cancellationToken);
        context.MemberNotifications.Add(new MemberNotification
        {
            RecipientId = recipientId,
            ActorId = actorId,
            Category = category,
            Message = $"{(string.IsNullOrWhiteSpace(displayName) ? "A member" : displayName)} {action}",
            TargetPath = category switch
            {
                NotificationCategory.Borrowing => "/borrowing",
                NotificationCategory.Donations => "/donations",
                NotificationCategory.Exchanges => "/exchanges",
                _ => "/messages"
            },
            CreatedAt = DateTimeOffset.UtcNow
        });
    }
}
