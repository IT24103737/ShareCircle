using Microsoft.EntityFrameworkCore;
using Npgsql;
using ShareCircle.Application.DTOs.Items;
using ShareCircle.Application.DTOs.Messages;
using ShareCircle.Application.Interfaces;
using ShareCircle.Domain.Entities;
using ShareCircle.Domain.Enums;
using ShareCircle.Infrastructure.Persistence;

namespace ShareCircle.Infrastructure.Services;

internal sealed class MessageService(ApplicationDbContext context) : IMessageService
{
    public async Task<ThreadWriteResult> StartThreadAsync(Guid memberId, Guid listingId,
        CancellationToken cancellationToken)
    {
        if (listingId == Guid.Empty) return new ThreadWriteResult(MessageWriteStatus.Invalid);
        var existing = await FindExistingAsync(memberId, listingId, cancellationToken);
        if (existing is not null) return new ThreadWriteResult(MessageWriteStatus.Saved, existing);

        var listing = await context.ItemListings.AsNoTracking().SingleOrDefaultAsync(item =>
            item.Id == listingId && !item.IsModerated && item.Status != ListingStatus.Archived && item.Category.IsActive &&
            context.Users.Any(owner => owner.Id == item.OwnerId && owner.IsActive &&
                owner.EmailConfirmed && owner.PhoneNumberConfirmed), cancellationToken);
        if (listing is null) return new ThreadWriteResult(MessageWriteStatus.NotFound);
        if (listing.OwnerId == memberId) return new ThreadWriteResult(MessageWriteStatus.Invalid);

        var now = DateTimeOffset.UtcNow;
        var thread = new MessageThread
        {
            ListingId = listingId, OwnerId = listing.OwnerId, ParticipantId = memberId,
            CreatedAt = now, UpdatedAt = now
        };
        context.MessageThreads.Add(thread);
        try { await context.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateException error) when (error.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            existing = await FindExistingAsync(memberId, listingId, cancellationToken);
            return existing is null ? new ThreadWriteResult(MessageWriteStatus.Conflict)
                : new ThreadWriteResult(MessageWriteStatus.Saved, existing);
        }
        return new ThreadWriteResult(MessageWriteStatus.Saved,
            new MessageThreadSummary(thread.Id, listing.Id, listing.Title, listing.OwnerId,
                await PublicNameAsync(listing.OwnerId, cancellationToken), now, null));
    }

    public async Task<MessageThreadPage> GetThreadsAsync(Guid memberId, ListingPageQuery query,
        CancellationToken cancellationToken)
    {
        var threads = context.MessageThreads.AsNoTracking().Where(thread =>
            thread.OwnerId == memberId || thread.ParticipantId == memberId);
        var count = await threads.CountAsync(cancellationToken);
        var offset = ((long)query.Page - 1) * query.PageSize;
        if (offset >= count) return new MessageThreadPage([], query.Page, query.PageSize, count);
        var rows = await threads.OrderByDescending(thread => thread.UpdatedAt).ThenByDescending(thread => thread.Id)
            .Skip((int)offset).Take(query.PageSize)
            .Select(thread => new
            {
                thread.Id, thread.ListingId, ListingTitle = thread.Listing.Title,
                OtherId = thread.OwnerId == memberId ? thread.ParticipantId : thread.OwnerId,
                thread.UpdatedAt,
                LastMessage = context.DirectMessages.Where(message => message.ThreadId == thread.Id)
                    .OrderByDescending(message => message.CreatedAt).ThenByDescending(message => message.Id)
                    .Select(message => message.Body).FirstOrDefault()
            }).ToListAsync(cancellationToken);
        var names = await PublicNamesAsync(rows.Select(row => row.OtherId).Distinct().ToArray(), cancellationToken);
        var items = rows.Select(row => new MessageThreadSummary(row.Id, row.ListingId, row.ListingTitle,
            row.OtherId, names.GetValueOrDefault(row.OtherId, "ShareCircle member"), row.UpdatedAt,
            row.LastMessage)).ToArray();
        return new MessageThreadPage(items, query.Page, query.PageSize, count);
    }

    public async Task<DirectMessagePage?> GetThreadAsync(Guid memberId, Guid threadId,
        ListingPageQuery query, CancellationToken cancellationToken)
    {
        var thread = await context.MessageThreads.AsNoTracking().Where(item => item.Id == threadId &&
            (item.OwnerId == memberId || item.ParticipantId == memberId))
            .Select(item => new { item.Id, item.ListingId, ListingTitle = item.Listing.Title,
                OtherId = item.OwnerId == memberId ? item.ParticipantId : item.OwnerId, item.UpdatedAt })
            .SingleOrDefaultAsync(cancellationToken);
        if (thread is null) return null;
        var messages = context.DirectMessages.AsNoTracking().Where(item => item.ThreadId == threadId);
        var count = await messages.CountAsync(cancellationToken);
        var offset = ((long)query.Page - 1) * query.PageSize;
        var items = offset >= count ? [] : await messages
            .OrderByDescending(item => item.CreatedAt).ThenByDescending(item => item.Id)
            .Skip((int)offset).Take(query.PageSize)
            .Select(item => new DirectMessageResponse(item.Id, item.SenderId, item.Body, item.CreatedAt))
            .ToListAsync(cancellationToken);
        var summary = new MessageThreadSummary(thread.Id, thread.ListingId, thread.ListingTitle,
            thread.OtherId, await PublicNameAsync(thread.OtherId, cancellationToken), thread.UpdatedAt, null);
        return new DirectMessagePage(summary, items, query.Page, query.PageSize, count);
    }

    public async Task<MessageWriteResult> SendAsync(Guid memberId, Guid threadId, string? body,
        CancellationToken cancellationToken)
    {
        var clean = body?.Trim();
        if (string.IsNullOrEmpty(clean) || clean.Length > 1000)
            return new MessageWriteResult(MessageWriteStatus.Invalid);
        var thread = await context.MessageThreads.Include(item => item.Listing)
            .SingleOrDefaultAsync(item => item.Id == threadId &&
                (item.OwnerId == memberId || item.ParticipantId == memberId), cancellationToken);
        if (thread is null) return new MessageWriteResult(MessageWriteStatus.NotFound);
        var recipientId = thread.OwnerId == memberId ? thread.ParticipantId : thread.OwnerId;
        if (!await context.Users.AnyAsync(user => user.Id == recipientId && user.IsActive &&
            user.EmailConfirmed && user.PhoneNumberConfirmed, cancellationToken))
            return new MessageWriteResult(MessageWriteStatus.Conflict);
        var cutoff = DateTimeOffset.UtcNow.AddHours(-1);
        if (await context.DirectMessages.CountAsync(message => message.SenderId == memberId &&
            message.CreatedAt >= cutoff, cancellationToken) >= 30)
            return new MessageWriteResult(MessageWriteStatus.RateLimited);

        var now = DateTimeOffset.UtcNow;
        var message = new DirectMessage { ThreadId = thread.Id, SenderId = memberId, Body = clean, CreatedAt = now };
        context.DirectMessages.Add(message);
        thread.UpdatedAt = now;
        await NotificationWriter.AddAsync(context, recipientId, memberId, NotificationCategory.Messages,
            $"sent you a message about {thread.Listing.Title}.", cancellationToken);
        try { await context.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateConcurrencyException) { return new MessageWriteResult(MessageWriteStatus.Conflict); }
        return new MessageWriteResult(MessageWriteStatus.Saved,
            new DirectMessageResponse(message.Id, memberId, clean, now));
    }

    private async Task<string> PublicNameAsync(Guid memberId, CancellationToken cancellationToken) =>
        await context.Users.AsNoTracking().Where(user => user.Id == memberId)
            .Select(user => user.PublicDisplayName).SingleOrDefaultAsync(cancellationToken)
            ?? "ShareCircle member";

    private async Task<MessageThreadSummary?> FindExistingAsync(Guid participantId, Guid listingId,
        CancellationToken cancellationToken)
    {
        var thread = await context.MessageThreads.AsNoTracking()
            .Where(item => item.ListingId == listingId && item.ParticipantId == participantId)
            .Select(item => new { item.Id, item.ListingId, ListingTitle = item.Listing.Title,
                item.OwnerId, item.UpdatedAt }).SingleOrDefaultAsync(cancellationToken);
        return thread is null ? null : new MessageThreadSummary(thread.Id, thread.ListingId,
            thread.ListingTitle, thread.OwnerId, await PublicNameAsync(thread.OwnerId, cancellationToken),
            thread.UpdatedAt, null);
    }

    private async Task<Dictionary<Guid, string>> PublicNamesAsync(Guid[] ids, CancellationToken cancellationToken) =>
        await context.Users.AsNoTracking().Where(user => ids.Contains(user.Id))
            .Select(user => new { user.Id, Name = user.PublicDisplayName ?? "ShareCircle member" })
            .ToDictionaryAsync(user => user.Id, user => user.Name, cancellationToken);
}
