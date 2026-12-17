using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using ShareCircle.Application.DTOs.Donations;
using ShareCircle.Application.DTOs.Items;
using ShareCircle.Application.Interfaces;
using ShareCircle.Domain.Entities;
using ShareCircle.Domain.Enums;
using ShareCircle.Infrastructure.Persistence;

namespace ShareCircle.Infrastructure.Services;

internal sealed class DonationRequestService(ApplicationDbContext context) : IDonationRequestService
{
    private static readonly Expression<Func<DonationRequest, DonationRequestResponse>> Project = request => new(
        request.Id, request.ListingId, request.Listing.Title, request.Listing.OwnerId,
        request.RecipientId, request.Status, request.OwnerHandoverConfirmedAt != null,
        request.CreatedAt, request.UpdatedAt);

    private static readonly Func<DonationRequest, DonationRequestResponse> Map = Project.Compile();

    public async Task<DonationWriteResult> CreateAsync(Guid recipientId, Guid listingId,
        CancellationToken cancellationToken)
    {
        if (listingId == Guid.Empty) return new DonationWriteResult(DonationWriteStatus.Invalid);
        var listing = await context.ItemListings.SingleOrDefaultAsync(item => item.Id == listingId &&
            item.ListingType == ListingType.Donate && !item.IsModerated && item.Status == ListingStatus.Available &&
            item.Category.IsActive && context.Users.Any(owner => owner.Id == item.OwnerId && owner.IsActive &&
                owner.EmailConfirmed && owner.PhoneNumberConfirmed), cancellationToken);
        if (listing is null) return new DonationWriteResult(DonationWriteStatus.NotFound);
        if (listing.OwnerId == recipientId) return new DonationWriteResult(DonationWriteStatus.Invalid);

        var request = DonationRequest.Create(listing, recipientId, DateTimeOffset.UtcNow);
        context.DonationRequests.Add(request);
        await NotificationWriter.AddAsync(context, listing.OwnerId, recipientId,
            NotificationCategory.Donations, $"requested your {listing.Title} donation.", cancellationToken);
        return await TrySaveAsync(cancellationToken)
            ? new DonationWriteResult(DonationWriteStatus.Saved, Map(request))
            : new DonationWriteResult(DonationWriteStatus.Conflict);
    }

    public Task<DonationRequestPage> GetOutgoingAsync(Guid recipientId, ListingPageQuery query,
        CancellationToken cancellationToken) => ReadPageAsync(context.DonationRequests.AsNoTracking()
        .Where(request => request.RecipientId == recipientId), query, cancellationToken);

    public Task<DonationRequestPage> GetIncomingAsync(Guid ownerId, ListingPageQuery query,
        CancellationToken cancellationToken) => ReadPageAsync(context.DonationRequests.AsNoTracking()
        .Where(request => request.Listing.OwnerId == ownerId), query, cancellationToken);

    public async Task<DonationWriteResult> ApproveAsync(Guid ownerId, Guid requestId,
        CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var listingId = await context.DonationRequests.AsNoTracking()
            .Where(request => request.Id == requestId && request.Listing.OwnerId == ownerId)
            .Select(request => request.ListingId).SingleOrDefaultAsync(cancellationToken);
        if (listingId == Guid.Empty) return new DonationWriteResult(DonationWriteStatus.NotFound);

        // A listing row lock serializes competing approvals for this one item.
        await context.ItemListings.FromSql($"""
            SELECT "ItemListings".*, "ItemListings".xmin
            FROM "ItemListings" WHERE "Id" = {listingId} FOR UPDATE
            """).SingleAsync(cancellationToken);
        var request = await FindForOwnerAsync(ownerId, requestId, cancellationToken);
        if (request is null) return new DonationWriteResult(DonationWriteStatus.NotFound);
        if (request.Status != DonationRequestStatus.Pending ||
            request.Listing.IsModerated || request.Listing.Status != ListingStatus.Available ||
            request.Listing.ListingType != ListingType.Donate ||
            !request.Listing.Category.IsActive ||
            !await context.Users.AnyAsync(user => user.Id == request.RecipientId && user.IsActive &&
                user.EmailConfirmed && user.PhoneNumberConfirmed, cancellationToken))
            return new DonationWriteResult(DonationWriteStatus.Conflict);

        var now = DateTimeOffset.UtcNow;
        request.Approve(now);
        request.Listing.Status = ListingStatus.Unavailable;
        request.Listing.UpdatedAt = now;
        await NotificationWriter.AddAsync(context, request.RecipientId, ownerId,
            NotificationCategory.Donations, $"approved your request for {request.Listing.Title}.", cancellationToken);
        if (!await TrySaveAsync(cancellationToken)) return new DonationWriteResult(DonationWriteStatus.Conflict);
        await transaction.CommitAsync(cancellationToken);
        return new DonationWriteResult(DonationWriteStatus.Saved, Map(request));
    }

    public async Task<DonationWriteResult> DeclineAsync(Guid ownerId, Guid requestId,
        CancellationToken cancellationToken)
    {
        var request = await FindForOwnerAsync(ownerId, requestId, cancellationToken);
        if (request is null) return new DonationWriteResult(DonationWriteStatus.NotFound);
        if (!request.Decline(DateTimeOffset.UtcNow)) return new DonationWriteResult(DonationWriteStatus.Conflict);
        await NotificationWriter.AddAsync(context, request.RecipientId, ownerId,
            NotificationCategory.Donations, $"declined your request for {request.Listing.Title}.", cancellationToken);
        return await SaveResultAsync(request, cancellationToken);
    }

    public async Task<DonationWriteResult> CancelAsync(Guid participantId, Guid requestId,
        CancellationToken cancellationToken)
    {
        var request = await context.DonationRequests.Include(item => item.Listing)
            .SingleOrDefaultAsync(item => item.Id == requestId &&
                (item.RecipientId == participantId || item.Listing.OwnerId == participantId), cancellationToken);
        if (request is null) return new DonationWriteResult(DonationWriteStatus.NotFound);
        var approved = request.Status == DonationRequestStatus.Approved;
        var now = DateTimeOffset.UtcNow;
        if (!request.Cancel(now)) return new DonationWriteResult(DonationWriteStatus.Conflict);
        if (approved)
        {
            request.Listing.Status = ListingStatus.Available;
            request.Listing.UpdatedAt = now;
        }
        var otherId = participantId == request.RecipientId ? request.Listing.OwnerId : request.RecipientId;
        await NotificationWriter.AddAsync(context, otherId, participantId,
            NotificationCategory.Donations, $"cancelled the donation request for {request.Listing.Title}.", cancellationToken);
        return await SaveResultAsync(request, cancellationToken);
    }

    public async Task<DonationWriteResult> ConfirmHandoverAsync(Guid ownerId, Guid requestId,
        CancellationToken cancellationToken)
    {
        var request = await FindForOwnerAsync(ownerId, requestId, cancellationToken);
        if (request is null) return new DonationWriteResult(DonationWriteStatus.NotFound);
        if (!request.ConfirmHandover(DateTimeOffset.UtcNow)) return new DonationWriteResult(DonationWriteStatus.Conflict);
        await NotificationWriter.AddAsync(context, request.RecipientId, ownerId,
            NotificationCategory.Donations, $"confirmed handover of {request.Listing.Title}.", cancellationToken);
        return await SaveResultAsync(request, cancellationToken);
    }

    public async Task<DonationWriteResult> ConfirmReceiptAsync(Guid recipientId, Guid requestId,
        CancellationToken cancellationToken)
    {
        var request = await context.DonationRequests.Include(item => item.Listing)
            .SingleOrDefaultAsync(item => item.Id == requestId && item.RecipientId == recipientId, cancellationToken);
        if (request is null) return new DonationWriteResult(DonationWriteStatus.NotFound);
        var now = DateTimeOffset.UtcNow;
        if (!request.Complete(now)) return new DonationWriteResult(DonationWriteStatus.Conflict);
        request.Listing.Archive(now);
        await NotificationWriter.AddAsync(context, request.Listing.OwnerId, recipientId,
            NotificationCategory.Donations, $"confirmed receipt of {request.Listing.Title}.", cancellationToken);
        return await SaveResultAsync(request, cancellationToken);
    }

    private Task<DonationRequest?> FindForOwnerAsync(Guid ownerId, Guid requestId,
        CancellationToken cancellationToken) => context.DonationRequests.Include(request => request.Listing)
        .ThenInclude(listing => listing.Category)
        .SingleOrDefaultAsync(request => request.Id == requestId && request.Listing.OwnerId == ownerId,
            cancellationToken);

    private static async Task<DonationRequestPage> ReadPageAsync(IQueryable<DonationRequest> requests,
        ListingPageQuery query, CancellationToken cancellationToken)
    {
        var count = await requests.CountAsync(cancellationToken);
        var offset = ((long)query.Page - 1) * query.PageSize;
        if (offset >= count) return new DonationRequestPage([], query.Page, query.PageSize, count);
        var items = await requests.OrderByDescending(request => request.CreatedAt)
            .ThenByDescending(request => request.Id).Skip((int)offset).Take(query.PageSize)
            .Select(Project).ToListAsync(cancellationToken);
        return new DonationRequestPage(items, query.Page, query.PageSize, count);
    }

    private async Task<DonationWriteResult> SaveResultAsync(DonationRequest request,
        CancellationToken cancellationToken) => await TrySaveAsync(cancellationToken)
        ? new DonationWriteResult(DonationWriteStatus.Saved, Map(request))
        : new DonationWriteResult(DonationWriteStatus.Conflict);

    private async Task<bool> TrySaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateConcurrencyException) { return false; }
        catch (DbUpdateException error) when (error.InnerException is PostgresException postgres &&
            postgres.SqlState == PostgresErrorCodes.UniqueViolation) { return false; }
    }
}
