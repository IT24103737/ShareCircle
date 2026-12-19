using Microsoft.EntityFrameworkCore;
using ShareCircle.Application.DTOs.Profiles;
using ShareCircle.Application.Interfaces;
using ShareCircle.Domain.Constants;
using ShareCircle.Domain.Entities;
using ShareCircle.Infrastructure.Persistence;

namespace ShareCircle.Infrastructure.Services;

internal sealed class ModerationService(ApplicationDbContext context) : IModerationService
{
    public async Task<ModerationPage<ModerationMember>> MembersAsync(int page, CancellationToken cancellationToken)
    {
        var count = await context.Users.CountAsync(cancellationToken);
        var items = await context.Users.AsNoTracking().OrderByDescending(user => user.CreatedAt).ThenBy(user => user.Id)
            .Skip((page - 1) * 20).Take(20).Select(user => new ModerationMember(user.Id,
                user.PublicDisplayName ?? ((user.FirstName + " " + user.LastName).Trim() == "" ? "Member " + user.Id.ToString().Substring(0, 8) : (user.FirstName + " " + user.LastName).Trim()), user.IsActive,
                context.UserRoles.Any(link => link.UserId == user.Id &&
                    context.Roles.Any(role => role.Id == link.RoleId && role.Name == Roles.Admin))))
            .ToListAsync(cancellationToken);
        return new(items, page, count);
    }

    public async Task<ModerationPage<ModerationListing>> ListingsAsync(int page, CancellationToken cancellationToken)
    {
        var count = await context.ItemListings.CountAsync(cancellationToken);
        var items = await context.ItemListings.AsNoTracking().OrderByDescending(item => item.CreatedAt).ThenBy(item => item.Id)
            .Skip((page - 1) * 20).Take(20).Select(item => new ModerationListing(item.Id, item.Title,
                item.IsModerated, item.Status.ToString())).ToListAsync(cancellationToken);
        return new(items, page, count);
    }

    public async Task<ModerationPage<ModerationCommunityRequest>> CommunityRequestsAsync(int page,
        CancellationToken cancellationToken)
    {
        var count = await context.CommunityItemRequests.CountAsync(cancellationToken);
        var items = await context.CommunityItemRequests.AsNoTracking()
            .OrderByDescending(item => item.CreatedAt).ThenBy(item => item.Id)
            .Skip((page - 1) * 20).Take(20)
            .Select(item => new ModerationCommunityRequest(item.Id, item.Title, item.IsModerated, item.IsClosed))
            .ToListAsync(cancellationToken);
        return new(items, page, count);
    }

    public async Task<ModerationStatus> SetCommunityRequestAsync(Guid actorId, Guid id,
        ModerationRequest request, CancellationToken cancellationToken)
    {
        var item = await context.CommunityItemRequests.SingleOrDefaultAsync(entry => entry.Id == id,
            cancellationToken);
        if (item is null) return ModerationStatus.NotFound;
        if (item.IsModerated == request.Restricted) return ModerationStatus.Saved;
        item.IsModerated = request.Restricted;
        item.UpdatedAt = DateTimeOffset.UtcNow;
        AddAudit(actorId, id, "CommunityRequest", request);
        try { await context.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateConcurrencyException) { return ModerationStatus.Conflict; }
        return ModerationStatus.Saved;
    }

    public async Task<ModerationStatus> SetMemberAsync(Guid actorId, Guid id, ModerationRequest request,
        CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var user = await context.LockUserAsync(id, cancellationToken);
        if (user is null) return ModerationStatus.NotFound;
        if (id == actorId || await context.UserRoles.AnyAsync(link => link.UserId == id &&
            context.Roles.Any(role => role.Id == link.RoleId && role.Name == Roles.Admin), cancellationToken))
            return ModerationStatus.Protected;
        if (user.IsActive == !request.Restricted) return ModerationStatus.Saved;
        var now = DateTimeOffset.UtcNow;
        await context.Users.Where(account => account.Id == id).ExecuteUpdateAsync(setters =>
            setters.SetProperty(account => account.IsActive, !request.Restricted)
                .SetProperty(account => account.UpdatedAt, now.UtcDateTime), cancellationToken);
        if (request.Restricted)
            await context.RefreshSessions.Where(session => session.UserId == id && session.RevokedAt == null)
                .ExecuteUpdateAsync(setters => setters.SetProperty(session => session.RevokedAt, now), cancellationToken);
        AddAudit(actorId, id, "Member", request);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ModerationStatus.Saved;
    }

    public async Task<ModerationStatus> SetListingAsync(Guid actorId, Guid id, ModerationRequest request,
        CancellationToken cancellationToken)
    {
        var listing = await context.ItemListings.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (listing is null) return ModerationStatus.NotFound;
        if (listing.IsModerated == request.Restricted) return ModerationStatus.Saved;
        listing.IsModerated = request.Restricted;
        listing.UpdatedAt = DateTimeOffset.UtcNow;
        AddAudit(actorId, id, "Listing", request);
        try { await context.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateConcurrencyException) { return ModerationStatus.Conflict; }
        return ModerationStatus.Saved;
    }

    private void AddAudit(Guid actorId, Guid targetId, string type, ModerationRequest request) =>
        context.ModerationActions.Add(new ModerationAction { ActorId = actorId, TargetId = targetId,
            TargetType = type, Action = request.Restricted ? "Restrict" : "Restore",
            Reason = request.Reason.Trim(), CreatedAt = DateTimeOffset.UtcNow });
}
