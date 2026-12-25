using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using ShareCircle.Application.DTOs.Borrowing;
using ShareCircle.Application.DTOs.Items;
using ShareCircle.Application.Interfaces;
using ShareCircle.Domain.Entities;
using ShareCircle.Domain.Enums;
using ShareCircle.Infrastructure.Persistence;

namespace ShareCircle.Infrastructure.Services;

internal sealed class BorrowRequestService(ApplicationDbContext context) : IBorrowRequestService
{
    private static readonly Expression<Func<BorrowRequest, BorrowRequestResponse>> Project = request => new(
        request.Id, request.ListingId, request.Listing.Title, request.Listing.OwnerId,
        request.BorrowerId, request.StartDate, request.EndDate, request.Status,
        request.CreatedAt, request.UpdatedAt,
        request.Transaction == null ? null : request.Transaction.Status,
        request.Transaction != null && request.Transaction.OwnerHandoverConfirmedAt != null,
        request.Transaction != null && request.Transaction.BorrowerReceiptConfirmedAt != null)
        { ReturnConditionReported = request.Transaction != null && request.Transaction.ReturnConditionReportedAt != null,
          BorrowerReturnConditionReported = request.Transaction != null && request.Transaction.BorrowerReturnConditionReportedAt != null };

    private static readonly Func<BorrowRequest, BorrowRequestResponse> Map = Project.Compile();

    public Task<byte[]?> GetPhotoAsync(Guid participantId, Guid requestId,
        CancellationToken cancellationToken) =>
        context.BorrowRequests.AsNoTracking()
            .Where(request => request.Id == requestId &&
                (request.BorrowerId == participantId || request.Listing.OwnerId == participantId))
            .Select(request => request.Listing.Photo == null ? null : request.Listing.Photo.Content)
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<BorrowWriteResult> CreateAsync(Guid borrowerId, CreateBorrowRequest input,
        CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (input.ListingId == Guid.Empty || input.StartDate < today || input.EndDate <= input.StartDate)
        {
            return new BorrowWriteResult(BorrowWriteStatus.Invalid);
        }

        var listing = await context.ItemListings.SingleOrDefaultAsync(item =>
            item.Id == input.ListingId && !item.IsModerated && item.Status == ListingStatus.Available &&
            item.ListingType == ListingType.Borrow && item.Category.IsActive &&
            context.Users.Any(owner => owner.Id == item.OwnerId && owner.IsActive &&
                owner.EmailConfirmed && owner.PhoneNumberConfirmed), cancellationToken);
        if (listing is null) return new BorrowWriteResult(BorrowWriteStatus.NotFound);
        if (listing.OwnerId == borrowerId) return new BorrowWriteResult(BorrowWriteStatus.Invalid);
        if (await IsOnLoanAsync(listing.Id, cancellationToken))
            return new BorrowWriteResult(BorrowWriteStatus.Conflict);

        var request = BorrowRequest.Create(listing.Id, borrowerId, input.StartDate, input.EndDate,
            DateTimeOffset.UtcNow);
        request.Listing = listing;
        context.BorrowRequests.Add(request);
        await NotificationWriter.AddAsync(context, listing.OwnerId, borrowerId,
            NotificationCategory.Borrowing, $"requested to borrow your {listing.Title}.", cancellationToken);
        return await TrySaveAsync(cancellationToken)
            ? new BorrowWriteResult(BorrowWriteStatus.Saved, Map(request))
            : new BorrowWriteResult(BorrowWriteStatus.Conflict);
    }

    public Task<BorrowRequestPage> GetOutgoingAsync(Guid borrowerId, BorrowRequestListQuery query,
        CancellationToken cancellationToken)
    {
        return ReadPageAsync(context.BorrowRequests.AsNoTracking().Where(request =>
            request.BorrowerId == borrowerId), query, cancellationToken);
    }

    public Task<BorrowRequestPage> GetIncomingAsync(Guid ownerId, BorrowRequestListQuery query,
        CancellationToken cancellationToken)
    {
        return ReadPageAsync(context.BorrowRequests.AsNoTracking().Where(request =>
            request.Listing.OwnerId == ownerId), query, cancellationToken);
    }

    public async Task<BorrowWriteResult> ApproveAsync(Guid ownerId, Guid requestId,
        CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var listingId = await context.BorrowRequests.AsNoTracking()
            .Where(item => item.Id == requestId && item.Listing.OwnerId == ownerId)
            .Select(item => item.ListingId).SingleOrDefaultAsync(cancellationToken);
        if (listingId == Guid.Empty) return new BorrowWriteResult(BorrowWriteStatus.NotFound);

        // Serialize approvals for the same listing before touching request rows.
        // This also keeps the listing update in the same transaction.
        await context.ItemListings.FromSql($"""
            SELECT "ItemListings".*, "ItemListings".xmin
            FROM "ItemListings" WHERE "Id" = {listingId} FOR UPDATE
            """).SingleAsync(cancellationToken);

        var request = await FindForOwnerAsync(ownerId, requestId, cancellationToken);
        if (request is null) return new BorrowWriteResult(BorrowWriteStatus.NotFound);
        if (request.Status != BorrowRequestStatus.Pending ||
            request.StartDate < DateOnly.FromDateTime(DateTime.UtcNow) ||
            request.Listing.IsModerated || request.Listing.Status != ListingStatus.Available ||
            request.Listing.ListingType != ListingType.Borrow ||
            !request.Listing.Category.IsActive ||
            await IsOnLoanAsync(listingId, cancellationToken) ||
            !await context.Users.AnyAsync(user => user.Id == request.BorrowerId && user.IsActive &&
                user.EmailConfirmed && user.PhoneNumberConfirmed, cancellationToken))
        {
            return new BorrowWriteResult(BorrowWriteStatus.Conflict);
        }

        var now = DateTimeOffset.UtcNow;
        request.Approve(now);
        request.Transaction = BorrowingTransaction.Create(request, now);
        context.BorrowingTransactions.Add(request.Transaction);
        // Touch the listing so a simultaneous archive or availability edit
        // must pass the same PostgreSQL row-version check as this approval.
        request.Listing.UpdatedAt = now;
        await NotificationWriter.AddAsync(context, request.BorrowerId, ownerId,
            NotificationCategory.Borrowing, $"approved your request for {request.Listing.Title}.", cancellationToken);
        if (!await TrySaveAsync(cancellationToken)) return new BorrowWriteResult(BorrowWriteStatus.Conflict);
        await transaction.CommitAsync(cancellationToken);
        return new BorrowWriteResult(BorrowWriteStatus.Saved, Map(request));
    }

    public async Task<BorrowWriteResult> DeclineAsync(Guid ownerId, Guid requestId,
        CancellationToken cancellationToken)
    {
        var request = await FindForOwnerAsync(ownerId, requestId, cancellationToken);
        if (request is null) return new BorrowWriteResult(BorrowWriteStatus.NotFound);
        if (!request.Decline(DateTimeOffset.UtcNow)) return new BorrowWriteResult(BorrowWriteStatus.Conflict);
        await NotificationWriter.AddAsync(context, request.BorrowerId, ownerId,
            NotificationCategory.Borrowing, $"declined your request for {request.Listing.Title}.", cancellationToken);

        return await TrySaveAsync(cancellationToken)
            ? new BorrowWriteResult(BorrowWriteStatus.Saved, Map(request))
            : new BorrowWriteResult(BorrowWriteStatus.Conflict);
    }

    public async Task<BorrowWriteResult> CancelAsync(Guid participantId, Guid requestId,
        CancellationToken cancellationToken)
    {
        var request = await context.BorrowRequests.Include(item => item.Listing).Include(item => item.Transaction)
            .SingleOrDefaultAsync(item => item.Id == requestId &&
                (item.BorrowerId == participantId || item.Listing.OwnerId == participantId), cancellationToken);
        if (request is null) return new BorrowWriteResult(BorrowWriteStatus.NotFound);
        var now = DateTimeOffset.UtcNow;
        if (request.Status == BorrowRequestStatus.Approved &&
            (request.Transaction is null || !request.Transaction.Cancel(now)))
            return new BorrowWriteResult(BorrowWriteStatus.Conflict);
        if (!request.Cancel(now)) return new BorrowWriteResult(BorrowWriteStatus.Conflict);
        var otherId = participantId == request.BorrowerId ? request.Listing.OwnerId : request.BorrowerId;
        await NotificationWriter.AddAsync(context, otherId, participantId,
            NotificationCategory.Borrowing, $"cancelled the borrowing request for {request.Listing.Title}.", cancellationToken);

        return await TrySaveAsync(cancellationToken)
            ? new BorrowWriteResult(BorrowWriteStatus.Saved, Map(request))
            : new BorrowWriteResult(BorrowWriteStatus.Conflict);
    }

    public Task<BorrowWriteResult> ConfirmOwnerHandoverAsync(Guid ownerId, Guid requestId,
        CancellationToken cancellationToken) => TransitionAsync(ownerId, requestId, true,
        (request, now) => request.Transaction!.ConfirmOwnerHandover(now),
        "confirmed handover of", cancellationToken);

    public Task<BorrowWriteResult> ConfirmBorrowerReceiptAsync(Guid borrowerId, Guid requestId,
        CancellationToken cancellationToken) => TransitionAsync(borrowerId, requestId, false,
        (request, now) => request.Transaction!.ConfirmBorrowerReceipt(now),
        "confirmed receipt of", cancellationToken);

    public Task<BorrowWriteResult> RequestReturnAsync(Guid borrowerId, Guid requestId,
        CancellationToken cancellationToken) => TransitionAsync(borrowerId, requestId, false,
        (request, now) => request.Transaction!.RequestReturn(now),
        "started the return of", cancellationToken);

    public Task<BorrowWriteResult> ConfirmReturnAsync(Guid ownerId, Guid requestId,
        CancellationToken cancellationToken) => TransitionAsync(ownerId, requestId, true,
        (request, now) => request.Transaction!.ConfirmReturn(now) && request.Complete(now),
        "confirmed the return of", cancellationToken);

    public async Task<BorrowWriteResult> ReportReturnConditionAsync(Guid ownerId, Guid requestId,
        ReturnConditionInput input, CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(input.Condition) || input.Note?.Trim().Length > 500)
            return new BorrowWriteResult(BorrowWriteStatus.Invalid);
        var request = await context.BorrowRequests.Include(item => item.Listing).Include(item => item.Transaction)
            .SingleOrDefaultAsync(item => item.Id == requestId && item.Listing.OwnerId == ownerId,
                cancellationToken);
        if (request is null) return new BorrowWriteResult(BorrowWriteStatus.NotFound);
        if (request.Transaction is null || !request.Transaction.ReportReturnCondition(input.Condition,
                string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim(), DateTimeOffset.UtcNow))
            return new BorrowWriteResult(BorrowWriteStatus.Conflict);
        return await TrySaveAsync(cancellationToken)
            ? new BorrowWriteResult(BorrowWriteStatus.Saved, Map(request))
            : new BorrowWriteResult(BorrowWriteStatus.Conflict);
    }

    public async Task<BorrowWriteResult> ReportBorrowerReturnConditionAsync(Guid borrowerId, Guid requestId,
        ReturnConditionInput input, CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(input.Condition) || input.Note?.Trim().Length > 500)
            return new BorrowWriteResult(BorrowWriteStatus.Invalid);
        var request = await context.BorrowRequests.Include(item => item.Listing).Include(item => item.Transaction)
            .SingleOrDefaultAsync(item => item.Id == requestId && item.BorrowerId == borrowerId,
                cancellationToken);
        if (request is null) return new BorrowWriteResult(BorrowWriteStatus.NotFound);
        if (request.Transaction is null || !request.Transaction.ReportBorrowerReturnCondition(input.Condition,
                string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim(), DateTimeOffset.UtcNow))
            return new BorrowWriteResult(BorrowWriteStatus.Conflict);
        return await TrySaveAsync(cancellationToken)
            ? new BorrowWriteResult(BorrowWriteStatus.Saved, Map(request))
            : new BorrowWriteResult(BorrowWriteStatus.Conflict);
    }

    private async Task<BorrowWriteResult> TransitionAsync(Guid actorId, Guid requestId, bool ownerAction,
        Func<BorrowRequest, DateTimeOffset, bool> transition, string action, CancellationToken cancellationToken)
    {
        var request = await context.BorrowRequests.Include(item => item.Listing).Include(item => item.Transaction)
            .SingleOrDefaultAsync(item => item.Id == requestId &&
                (ownerAction ? item.Listing.OwnerId == actorId : item.BorrowerId == actorId), cancellationToken);
        if (request is null) return new BorrowWriteResult(BorrowWriteStatus.NotFound);
        if (request.Status != BorrowRequestStatus.Approved || request.Transaction is null ||
            !transition(request, DateTimeOffset.UtcNow)) return new BorrowWriteResult(BorrowWriteStatus.Conflict);
        var recipientId = ownerAction ? request.BorrowerId : request.Listing.OwnerId;
        await NotificationWriter.AddAsync(context, recipientId, actorId,
            NotificationCategory.Borrowing, $"{action} {request.Listing.Title}.", cancellationToken);

        return await TrySaveAsync(cancellationToken)
            ? new BorrowWriteResult(BorrowWriteStatus.Saved, Map(request))
            : new BorrowWriteResult(BorrowWriteStatus.Conflict);
    }

    private Task<BorrowRequest?> FindForOwnerAsync(Guid ownerId, Guid requestId,
        CancellationToken cancellationToken)
    {
        return context.BorrowRequests.Include(request => request.Listing)
            .ThenInclude(listing => listing.Category)
            .SingleOrDefaultAsync(request => request.Id == requestId &&
                request.Listing.OwnerId == ownerId, cancellationToken);
    }

    private Task<bool> IsOnLoanAsync(Guid listingId, CancellationToken cancellationToken) =>
        context.BorrowingTransactions.AnyAsync(transaction => transaction.ListingId == listingId &&
            ((transaction.Status == BorrowingTransactionStatus.Reserved &&
              transaction.OwnerHandoverConfirmedAt != null) ||
             transaction.Status == BorrowingTransactionStatus.Active ||
             transaction.Status == BorrowingTransactionStatus.ReturnPending), cancellationToken);

    private static async Task<BorrowRequestPage> ReadPageAsync(IQueryable<BorrowRequest> requests,
        BorrowRequestListQuery query, CancellationToken cancellationToken)
    {
        requests = query.Group switch
        {
            BorrowRequestGroup.Ongoing => requests.Where(request => request.Status == BorrowRequestStatus.Pending ||
                request.Status == BorrowRequestStatus.Approved),
            BorrowRequestGroup.Completed => requests.Where(request => request.Status == BorrowRequestStatus.Completed),
            BorrowRequestGroup.Closed => requests.Where(request => request.Status == BorrowRequestStatus.Declined ||
                request.Status == BorrowRequestStatus.Cancelled),
            _ => requests
        };
        var count = await requests.CountAsync(cancellationToken);
        var offset = ((long)query.Page - 1) * query.PageSize;
        if (offset >= count) return new BorrowRequestPage([], query.Page, query.PageSize, count);

        var items = await requests.OrderByDescending(request => request.CreatedAt)
            .ThenByDescending(request => request.Id)
            .Skip((int)offset).Take(query.PageSize).Select(Project).ToListAsync(cancellationToken);
        return new BorrowRequestPage(items, query.Page, query.PageSize, count);
    }

    private async Task<bool> TrySaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
        catch (DbUpdateException error) when (error.InnerException is PostgresException postgres &&
            postgres.SqlState is PostgresErrorCodes.UniqueViolation or PostgresErrorCodes.ExclusionViolation)
        {
            return false;
        }
    }
}
