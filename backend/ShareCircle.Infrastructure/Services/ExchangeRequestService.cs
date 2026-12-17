using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using ShareCircle.Application.DTOs.Exchanges;
using ShareCircle.Application.DTOs.Items;
using ShareCircle.Application.Interfaces;
using ShareCircle.Domain.Entities;
using ShareCircle.Domain.Enums;
using ShareCircle.Infrastructure.Persistence;

namespace ShareCircle.Infrastructure.Services;

internal sealed class ExchangeRequestService(ApplicationDbContext context) : IExchangeRequestService
{
    private static readonly Expression<Func<ExchangeRequest, ExchangeRequestResponse>> Project = request => new(
        request.Id, request.RequestedListingId, request.RequestedListing.Title, request.RequestedListing.OwnerId,
        request.OfferedListingId, request.OfferedListing.Title, request.RequesterId, request.Status,
        request.RequesterConfirmedAt != null, request.OwnerConfirmedAt != null,
        request.CreatedAt, request.UpdatedAt);

    private static readonly Func<ExchangeRequest, ExchangeRequestResponse> Map = Project.Compile();

    public async Task<ExchangeWriteResult> CreateAsync(Guid requesterId, CreateExchangeRequest input,
        CancellationToken cancellationToken)
    {
        if (input.RequestedListingId == Guid.Empty || input.OfferedListingId == Guid.Empty ||
            input.RequestedListingId == input.OfferedListingId)
            return new ExchangeWriteResult(ExchangeWriteStatus.Invalid);

        var listings = await context.ItemListings.Where(item =>
            (item.Id == input.RequestedListingId || item.Id == input.OfferedListingId) &&
            item.ListingType == ListingType.Exchange && !item.IsModerated && item.Status == ListingStatus.Available &&
            item.Category.IsActive && context.Users.Any(owner => owner.Id == item.OwnerId && owner.IsActive &&
                owner.EmailConfirmed && owner.PhoneNumberConfirmed)).ToListAsync(cancellationToken);
        var requested = listings.SingleOrDefault(item => item.Id == input.RequestedListingId);
        var offered = listings.SingleOrDefault(item => item.Id == input.OfferedListingId);
        if (requested is null || offered is null) return new ExchangeWriteResult(ExchangeWriteStatus.NotFound);
        if (requested.OwnerId == requesterId || offered.OwnerId != requesterId)
            return new ExchangeWriteResult(ExchangeWriteStatus.Invalid);

        var request = ExchangeRequest.Create(requested, offered, requesterId, DateTimeOffset.UtcNow);
        context.ExchangeRequests.Add(request);
        await NotificationWriter.AddAsync(context, requested.OwnerId, requesterId,
            NotificationCategory.Exchanges,
            $"offered {offered.Title} in exchange for your {requested.Title}.", cancellationToken);
        return await SaveResultAsync(request, cancellationToken);
    }

    public Task<ExchangeRequestPage> GetOutgoingAsync(Guid requesterId, ListingPageQuery query,
        CancellationToken cancellationToken) => ReadPageAsync(context.ExchangeRequests.AsNoTracking()
        .Where(request => request.RequesterId == requesterId), query, cancellationToken);

    public Task<ExchangeRequestPage> GetIncomingAsync(Guid ownerId, ListingPageQuery query,
        CancellationToken cancellationToken) => ReadPageAsync(context.ExchangeRequests.AsNoTracking()
        .Where(request => request.RequestedListing.OwnerId == ownerId), query, cancellationToken);

    public async Task<ExchangeWriteResult> ApproveAsync(Guid ownerId, Guid requestId,
        CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var pair = await context.ExchangeRequests.AsNoTracking()
            .Where(request => request.Id == requestId && request.RequestedListing.OwnerId == ownerId)
            .Select(request => new { request.RequestedListingId, request.OfferedListingId })
            .SingleOrDefaultAsync(cancellationToken);
        if (pair is null) return new ExchangeWriteResult(ExchangeWriteStatus.NotFound);

        // Acquire both listing locks in a stable order to avoid crossed-swap deadlocks.
        foreach (var id in new[] { pair.RequestedListingId, pair.OfferedListingId }.Order())
        {
            await context.ItemListings.FromSql($"""
                SELECT "ItemListings".*, "ItemListings".xmin
                FROM "ItemListings" WHERE "Id" = {id} FOR UPDATE
                """).SingleAsync(cancellationToken);
        }

        var request = await FindForOwnerAsync(ownerId, requestId, cancellationToken);
        if (request is null) return new ExchangeWriteResult(ExchangeWriteStatus.NotFound);
        if (request.Status != ExchangeRequestStatus.Pending ||
            !await ListingsEligibleAsync(request, cancellationToken))
            return new ExchangeWriteResult(ExchangeWriteStatus.Conflict);

        var now = DateTimeOffset.UtcNow;
        request.Approve(now);
        request.RequestedListing.Status = ListingStatus.Unavailable;
        request.RequestedListing.UpdatedAt = now;
        request.OfferedListing.Status = ListingStatus.Unavailable;
        request.OfferedListing.UpdatedAt = now;
        await NotificationWriter.AddAsync(context, request.RequesterId, ownerId,
            NotificationCategory.Exchanges,
            $"approved your exchange for {request.RequestedListing.Title}.", cancellationToken);
        if (!await TrySaveAsync(cancellationToken)) return new ExchangeWriteResult(ExchangeWriteStatus.Conflict);
        await transaction.CommitAsync(cancellationToken);
        return new ExchangeWriteResult(ExchangeWriteStatus.Saved, Map(request));
    }

    public async Task<ExchangeWriteResult> DeclineAsync(Guid ownerId, Guid requestId,
        CancellationToken cancellationToken)
    {
        var request = await FindForOwnerAsync(ownerId, requestId, cancellationToken);
        if (request is null) return new ExchangeWriteResult(ExchangeWriteStatus.NotFound);
        if (!request.Decline(DateTimeOffset.UtcNow)) return new ExchangeWriteResult(ExchangeWriteStatus.Conflict);
        await NotificationWriter.AddAsync(context, request.RequesterId, ownerId,
            NotificationCategory.Exchanges,
            $"declined your exchange for {request.RequestedListing.Title}.", cancellationToken);
        return await SaveResultAsync(request, cancellationToken);
    }

    public async Task<ExchangeWriteResult> CancelAsync(Guid participantId, Guid requestId,
        CancellationToken cancellationToken)
    {
        var request = await FindForParticipantAsync(participantId, requestId, cancellationToken);
        if (request is null) return new ExchangeWriteResult(ExchangeWriteStatus.NotFound);
        var approved = request.Status == ExchangeRequestStatus.Approved;
        var now = DateTimeOffset.UtcNow;
        if (!request.Cancel(now)) return new ExchangeWriteResult(ExchangeWriteStatus.Conflict);
        if (approved)
        {
            request.RequestedListing.Status = ListingStatus.Available;
            request.RequestedListing.UpdatedAt = now;
            request.OfferedListing.Status = ListingStatus.Available;
            request.OfferedListing.UpdatedAt = now;
        }
        var otherId = participantId == request.RequesterId ? request.RequestedListing.OwnerId : request.RequesterId;
        await NotificationWriter.AddAsync(context, otherId, participantId,
            NotificationCategory.Exchanges,
            $"cancelled the exchange for {request.RequestedListing.Title}.", cancellationToken);
        return await SaveResultAsync(request, cancellationToken);
    }

    public async Task<ExchangeWriteResult> ConfirmAsync(Guid participantId, Guid requestId,
        CancellationToken cancellationToken)
    {
        var request = await FindForParticipantAsync(participantId, requestId, cancellationToken);
        if (request is null) return new ExchangeWriteResult(ExchangeWriteStatus.NotFound);
        var now = DateTimeOffset.UtcNow;
        if (!request.Confirm(participantId, now)) return new ExchangeWriteResult(ExchangeWriteStatus.Conflict);
        if (request.Status == ExchangeRequestStatus.Completed)
        {
            request.RequestedListing.Archive(now);
            request.OfferedListing.Archive(now);
        }
        var otherId = participantId == request.RequesterId ? request.RequestedListing.OwnerId : request.RequesterId;
        await NotificationWriter.AddAsync(context, otherId, participantId,
            NotificationCategory.Exchanges,
            $"confirmed the exchange for {request.RequestedListing.Title}.", cancellationToken);
        return await SaveResultAsync(request, cancellationToken);
    }

    private async Task<bool> ListingsEligibleAsync(ExchangeRequest request, CancellationToken cancellationToken)
    {
        var requested = request.RequestedListing;
        var offered = request.OfferedListing;
        return requested.Id != offered.Id && requested.OwnerId != request.RequesterId &&
            offered.OwnerId == request.RequesterId && !requested.IsModerated && !offered.IsModerated && requested.Status == ListingStatus.Available &&
            offered.Status == ListingStatus.Available && requested.ListingType == ListingType.Exchange &&
            offered.ListingType == ListingType.Exchange && requested.Category.IsActive && offered.Category.IsActive &&
            await context.Users.CountAsync(user => (user.Id == requested.OwnerId || user.Id == request.RequesterId) &&
                user.IsActive && user.EmailConfirmed && user.PhoneNumberConfirmed, cancellationToken) == 2;
    }

    private Task<ExchangeRequest?> FindForOwnerAsync(Guid ownerId, Guid requestId,
        CancellationToken cancellationToken) => context.ExchangeRequests
        .Include(request => request.RequestedListing).ThenInclude(item => item.Category)
        .Include(request => request.OfferedListing).ThenInclude(item => item.Category)
        .SingleOrDefaultAsync(request => request.Id == requestId && request.RequestedListing.OwnerId == ownerId,
            cancellationToken);

    private Task<ExchangeRequest?> FindForParticipantAsync(Guid participantId, Guid requestId,
        CancellationToken cancellationToken) => context.ExchangeRequests
        .Include(request => request.RequestedListing).Include(request => request.OfferedListing)
        .SingleOrDefaultAsync(request => request.Id == requestId &&
            (request.RequesterId == participantId || request.RequestedListing.OwnerId == participantId), cancellationToken);

    private static async Task<ExchangeRequestPage> ReadPageAsync(IQueryable<ExchangeRequest> requests,
        ListingPageQuery query, CancellationToken cancellationToken)
    {
        var count = await requests.CountAsync(cancellationToken);
        var offset = ((long)query.Page - 1) * query.PageSize;
        if (offset >= count) return new ExchangeRequestPage([], query.Page, query.PageSize, count);
        var items = await requests.OrderByDescending(request => request.CreatedAt)
            .ThenByDescending(request => request.Id).Skip((int)offset).Take(query.PageSize)
            .Select(Project).ToListAsync(cancellationToken);
        return new ExchangeRequestPage(items, query.Page, query.PageSize, count);
    }

    private async Task<ExchangeWriteResult> SaveResultAsync(ExchangeRequest request,
        CancellationToken cancellationToken) => await TrySaveAsync(cancellationToken)
        ? new ExchangeWriteResult(ExchangeWriteStatus.Saved, Map(request))
        : new ExchangeWriteResult(ExchangeWriteStatus.Conflict);

    private async Task<bool> TrySaveAsync(CancellationToken cancellationToken)
    {
        try { await context.SaveChangesAsync(cancellationToken); return true; }
        catch (DbUpdateConcurrencyException) { return false; }
        catch (DbUpdateException error) when (error.InnerException is PostgresException postgres &&
            postgres.SqlState == PostgresErrorCodes.UniqueViolation) { return false; }
    }
}
