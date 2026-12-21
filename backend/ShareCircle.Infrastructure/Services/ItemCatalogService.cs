using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using ShareCircle.Application.DTOs.Items;
using ShareCircle.Application.Interfaces;
using ShareCircle.Domain.Entities;
using ShareCircle.Domain.Enums;
using ShareCircle.Infrastructure.Persistence;

namespace ShareCircle.Infrastructure.Services;

internal sealed class ItemCatalogService(ApplicationDbContext context) : IItemCatalogService
{
    private static readonly Expression<Func<ItemListing, ListingResponse>> ProjectListing = listing => new(
        listing.Id, listing.OwnerId, listing.CategoryId, listing.Category.Name,
        listing.Title, listing.Description, listing.Condition, listing.ListingType,
        listing.Status, listing.City, listing.CreatedAt, listing.UpdatedAt, listing.Photo != null)
        { IsModerated = listing.IsModerated };

    private static readonly Func<ItemListing, ListingResponse> MapListing = ProjectListing.Compile();

    public async Task<IReadOnlyList<CategoryResponse>> GetCategoriesAsync(CancellationToken cancellationToken)
    {
        return await context.ItemCategories.AsNoTracking()
            .Where(category => category.IsActive)
            .OrderBy(category => category.Name)
            .Select(category => new CategoryResponse(category.Id, category.Name, category.Description))
            .ToListAsync(cancellationToken);
    }

    public Task<ListingPage> DiscoverAsync(ListingQuery query, CancellationToken cancellationToken)
    {
        var listings = PublicListings();
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{EscapeLikePattern(query.Search.Trim())}%";
            listings = listings.Where(listing => EF.Functions.ILike(listing.Title, pattern, "\\") ||
                EF.Functions.ILike(listing.Description, pattern, "\\"));
        }

        if (query.CategoryId is Guid categoryId)
        {
            listings = listings.Where(listing => listing.CategoryId == categoryId);
        }

        if (query.OwnerId is Guid ownerId)
        {
            listings = listings.Where(listing => listing.OwnerId == ownerId);
        }

        if (query.ListingType is ListingType listingType)
        {
            listings = listings.Where(listing => listing.ListingType == listingType);
        }

        if (!string.IsNullOrWhiteSpace(query.City))
        {
            var city = EscapeLikePattern(query.City.Trim());
            listings = listings.Where(listing => EF.Functions.ILike(listing.City, city, "\\"));
        }

        if (query.IsAvailable is bool available)
        {
            listings = available
                ? listings.Where(listing => listing.Status == ListingStatus.Available &&
                    !context.BorrowingTransactions.Any(transaction => transaction.ListingId == listing.Id &&
                        ((transaction.Status == BorrowingTransactionStatus.Reserved &&
                          transaction.OwnerHandoverConfirmedAt != null) ||
                         transaction.Status == BorrowingTransactionStatus.Active ||
                         transaction.Status == BorrowingTransactionStatus.ReturnPending)))
                : listings.Where(listing => listing.Status == ListingStatus.Unavailable ||
                    context.BorrowingTransactions.Any(transaction => transaction.ListingId == listing.Id &&
                        ((transaction.Status == BorrowingTransactionStatus.Reserved &&
                          transaction.OwnerHandoverConfirmedAt != null) ||
                         transaction.Status == BorrowingTransactionStatus.Active ||
                         transaction.Status == BorrowingTransactionStatus.ReturnPending)));
        }

        return ReadPageAsync(listings, query, cancellationToken);
    }

    public async Task<ListingResponse?> GetPublicListingAsync(Guid id, CancellationToken cancellationToken)
    {
        var listing = await PublicListings().Where(item => item.Id == id)
            .Select(ProjectListing).SingleOrDefaultAsync(cancellationToken);
        if (listing is null) return null;
        return (await MarkOnLoanAsync([listing], cancellationToken))[0];
    }

    public async Task<ListingHistory?> GetPublicHistoryAsync(Guid id, CancellationToken cancellationToken)
    {
        var listing = await PublicListings().Where(item => item.Id == id)
            .Select(item => new { item.Condition, item.CreatedAt }).SingleOrDefaultAsync(cancellationToken);
        if (listing is null) return null;

        var transactions = await context.BorrowingTransactions.AsNoTracking()
            .Where(item => item.ListingId == id && item.BorrowerReceiptConfirmedAt != null)
            .OrderByDescending(item => item.BorrowerReceiptConfirmedAt).Take(50)
            .Select(item => new { item.BorrowerReceiptConfirmedAt, item.ReturnedAt,
                item.ReturnCondition, item.ReturnConditionNote, item.ReturnConditionReportedAt,
                item.BorrowerReturnCondition, item.BorrowerReturnConditionNote, item.BorrowerReturnConditionReportedAt })
            .ToListAsync(cancellationToken);
        var events = new List<ListingHistoryEvent> { new("Listed", listing.CreatedAt) };
        foreach (var transaction in transactions)
        {
            events.Add(new("Borrowed", transaction.BorrowerReceiptConfirmedAt!.Value));
            if (transaction.ReturnedAt is { } returnedAt)
                events.Add(new("Returned", returnedAt));
            if (transaction.ReturnConditionReportedAt is { } reportedAt)
                events.Add(new("Owner condition report", reportedAt,
                    transaction.ReturnCondition, transaction.ReturnConditionNote));
            if (transaction.BorrowerReturnConditionReportedAt is { } borrowerReportedAt)
                events.Add(new("Borrower condition report", borrowerReportedAt,
                    transaction.BorrowerReturnCondition, transaction.BorrowerReturnConditionNote));
        }
        events.Sort((left, right) => right.OccurredAt.CompareTo(left.OccurredAt));
        return new ListingHistory(listing.Condition, events);
    }

    public async Task<ListingPage> GetOwnerListingsAsync(Guid ownerId, ListingPageQuery query, CancellationToken cancellationToken)
    {
        var page = await ReadPageAsync(context.ItemListings.AsNoTracking().Where(listing => listing.OwnerId == ownerId),
            query, cancellationToken);
        var archivedIds = page.Items.Where(item => item.Status == ListingStatus.Archived)
            .Select(item => item.Id).ToArray();
        if (archivedIds.Length == 0) return page;

        var donatedIds = await context.DonationRequests.AsNoTracking()
            .Where(request => archivedIds.Contains(request.ListingId) &&
                request.Status == DonationRequestStatus.Completed)
            .Select(request => request.ListingId).ToListAsync(cancellationToken);
        var exchangedPairs = await context.ExchangeRequests.AsNoTracking()
            .Where(request => request.Status == ExchangeRequestStatus.Completed &&
                (archivedIds.Contains(request.RequestedListingId) || archivedIds.Contains(request.OfferedListingId)))
            .Select(request => new { request.RequestedListingId, request.OfferedListingId })
            .ToListAsync(cancellationToken);
        var transferredIds = donatedIds.ToHashSet();
        foreach (var pair in exchangedPairs)
        {
            transferredIds.Add(pair.RequestedListingId);
            transferredIds.Add(pair.OfferedListingId);
        }
        return page with { Items = page.Items.Select(item => item with
            { CanRestore = !transferredIds.Contains(item.Id) }).ToArray() };
    }

    public Task<ListingPage> GetWishlistAsync(Guid userId, ListingPageQuery query, CancellationToken cancellationToken)
    {
        var saved = PublicListings().Where(listing =>
            context.WishlistEntries.Any(entry => entry.UserId == userId && entry.ListingId == listing.Id));
        return ReadPageAsync(saved, query, cancellationToken);
    }

    public Task<bool> IsWishlistedAsync(Guid userId, Guid listingId, CancellationToken cancellationToken)
    {
        return context.WishlistEntries.AsNoTracking().AnyAsync(entry =>
            entry.UserId == userId && entry.ListingId == listingId, cancellationToken);
    }

    public async Task<ListingWriteStatus> AddToWishlistAsync(Guid userId, Guid listingId, CancellationToken cancellationToken)
    {
        var listing = await PublicListings().Where(item => item.Id == listingId)
            .Select(item => new { item.OwnerId }).SingleOrDefaultAsync(cancellationToken);
        if (listing is null || listing.OwnerId == userId)
        {
            return ListingWriteStatus.NotFound;
        }

        if (await IsWishlistedAsync(userId, listingId, cancellationToken))
        {
            return ListingWriteStatus.Saved;
        }

        context.WishlistEntries.Add(new WishlistEntry
        {
            UserId = userId,
            ListingId = listingId,
            CreatedAt = DateTimeOffset.UtcNow
        });
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Concurrent saves have the same successful result for the user.
        }

        return ListingWriteStatus.Saved;
    }

    public async Task RemoveFromWishlistAsync(Guid userId, Guid listingId, CancellationToken cancellationToken)
    {
        await context.WishlistEntries.Where(entry => entry.UserId == userId && entry.ListingId == listingId)
            .ExecuteDeleteAsync(cancellationToken);
    }

    public Task<byte[]?> GetPublicPhotoAsync(Guid listingId, CancellationToken cancellationToken)
    {
        return context.ListingPhotos.AsNoTracking()
            .Where(photo => photo.ListingId == listingId && PublicListings().Any(listing => listing.Id == listingId))
            .Select(photo => photo.Content)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<ListingWriteStatus> SavePhotoAsync(Guid ownerId, Guid listingId, byte[] input, CancellationToken cancellationToken)
    {
        var listing = await FindOwnedListingAsync(ownerId, listingId, cancellationToken);
        if (listing is null || listing.Status == ListingStatus.Archived) return ListingWriteStatus.NotFound;
        if (await HasApprovedTransferAsync(listingId, cancellationToken)) return ListingWriteStatus.Conflict;

        var clean = PngPhotoSanitizer.Sanitize(input);
        if (clean is null) return ListingWriteStatus.InvalidPhoto;

        var now = DateTimeOffset.UtcNow;
        if (listing.Photo is null)
        {
            listing.Photo = new ListingPhoto { ListingId = listingId, Content = clean, UpdatedAt = now };
        }
        else
        {
            listing.Photo.Content = clean;
            listing.Photo.UpdatedAt = now;
        }
        listing.UpdatedAt = now;
        return await TrySaveAsync(cancellationToken) ? ListingWriteStatus.Saved : ListingWriteStatus.Conflict;
    }

    public async Task<ListingWriteStatus> RemovePhotoAsync(Guid ownerId, Guid listingId, CancellationToken cancellationToken)
    {
        var listing = await FindOwnedListingAsync(ownerId, listingId, cancellationToken);
        if (listing is null || listing.Status == ListingStatus.Archived) return ListingWriteStatus.NotFound;
        if (await HasApprovedTransferAsync(listingId, cancellationToken)) return ListingWriteStatus.Conflict;
        if (listing.Photo is null) return ListingWriteStatus.Saved;

        context.ListingPhotos.Remove(listing.Photo);
        listing.UpdatedAt = DateTimeOffset.UtcNow;
        return await TrySaveAsync(cancellationToken) ? ListingWriteStatus.Saved : ListingWriteStatus.Conflict;
    }

    public async Task<ListingWriteResult> CreateAsync(Guid ownerId, ListingRequest request, CancellationToken cancellationToken)
    {
        var category = await FindCategoryAsync(request.CategoryId, cancellationToken);
        if (category is null)
        {
            return new ListingWriteResult(ListingWriteStatus.InvalidCategory);
        }

        var now = DateTimeOffset.UtcNow;
        var listing = new ItemListing { OwnerId = ownerId, CreatedAt = now };
        ApplyRequest(listing, category, request, now);
        context.ItemListings.Add(listing);
        await context.SaveChangesAsync(cancellationToken);
        return new ListingWriteResult(ListingWriteStatus.Saved, MapListing(listing));
    }

    public async Task<ListingWriteResult> UpdateAsync(Guid ownerId, Guid id, ListingRequest request, CancellationToken cancellationToken)
    {
        var listing = await FindOwnedListingAsync(ownerId, id, cancellationToken);
        if (listing is null || listing.Status == ListingStatus.Archived)
        {
            return new ListingWriteResult(ListingWriteStatus.NotFound);
        }

        var category = await FindCategoryAsync(request.CategoryId, cancellationToken);
        if (category is null)
        {
            return new ListingWriteResult(ListingWriteStatus.InvalidCategory);
        }

        if ((!request.IsAvailable || request.ListingType != ListingType.Borrow) &&
            await context.BorrowRequests.AnyAsync(borrowing => borrowing.ListingId == id &&
                borrowing.Status == BorrowRequestStatus.Approved, cancellationToken))
        {
            return new ListingWriteResult(ListingWriteStatus.Conflict);
        }

        if (await HasApprovedTransferAsync(id, cancellationToken))
        {
            return new ListingWriteResult(ListingWriteStatus.Conflict);
        }

        ApplyRequest(listing, category, request, DateTimeOffset.UtcNow);
        return await TrySaveAsync(cancellationToken)
            ? new ListingWriteResult(ListingWriteStatus.Saved, MapListing(listing))
            : new ListingWriteResult(ListingWriteStatus.Conflict);
    }

    public async Task<ListingWriteStatus> ArchiveAsync(Guid ownerId, Guid id, CancellationToken cancellationToken)
    {
        var listing = await FindOwnedListingAsync(ownerId, id, cancellationToken);
        if (listing is null)
        {
            return ListingWriteStatus.NotFound;
        }

        if (listing.Status == ListingStatus.Archived)
        {
            return ListingWriteStatus.Saved;
        }

        if (await context.BorrowRequests.AnyAsync(borrowing => borrowing.ListingId == id &&
            borrowing.Status == BorrowRequestStatus.Approved, cancellationToken) ||
            await HasApprovedTransferAsync(id, cancellationToken))
        {
            return ListingWriteStatus.Conflict;
        }

        listing.Archive(DateTimeOffset.UtcNow);
        return await TrySaveAsync(cancellationToken) ? ListingWriteStatus.Saved : ListingWriteStatus.Conflict;
    }

    public async Task<ListingWriteStatus> RestoreAsync(Guid ownerId, Guid id, CancellationToken cancellationToken)
    {
        var listing = await FindOwnedListingAsync(ownerId, id, cancellationToken);
        if (listing is null) return ListingWriteStatus.NotFound;
        if (listing.Status == ListingStatus.Available) return ListingWriteStatus.Saved;
        if (listing.Status != ListingStatus.Archived) return ListingWriteStatus.Conflict;
        if (!await context.ItemCategories.AnyAsync(category => category.Id == listing.CategoryId &&
            category.IsActive, cancellationToken)) return ListingWriteStatus.InvalidCategory;

        // A completed donation or exchange transferred ownership of the item.
        // Its historical listing must never become available under the old owner.
        if (await context.DonationRequests.AnyAsync(request => request.ListingId == id &&
            request.Status == DonationRequestStatus.Completed, cancellationToken) ||
            await context.ExchangeRequests.AnyAsync(request =>
                (request.RequestedListingId == id || request.OfferedListingId == id) &&
                request.Status == ExchangeRequestStatus.Completed, cancellationToken))
            return ListingWriteStatus.Transferred;

        listing.Restore(DateTimeOffset.UtcNow);
        return await TrySaveAsync(cancellationToken) ? ListingWriteStatus.Saved : ListingWriteStatus.Conflict;
    }

    private async Task<bool> HasApprovedTransferAsync(Guid listingId, CancellationToken cancellationToken) =>
        await context.DonationRequests.AnyAsync(donation => donation.ListingId == listingId &&
            donation.Status == DonationRequestStatus.Approved, cancellationToken) ||
        await context.ExchangeRequests.AnyAsync(exchange =>
            (exchange.RequestedListingId == listingId || exchange.OfferedListingId == listingId) &&
            exchange.Status == ExchangeRequestStatus.Approved, cancellationToken);

    private IQueryable<ItemListing> PublicListings() => context.ItemListings.AsNoTracking()
        .Where(listing => !listing.IsModerated && listing.Status != ListingStatus.Archived && listing.Category.IsActive &&
            context.Users.Any(owner => owner.Id == listing.OwnerId && owner.IsActive &&
                owner.EmailConfirmed && owner.PhoneNumberConfirmed));

    private async Task<ListingPage> ReadPageAsync(
        IQueryable<ItemListing> listings, ListingPageQuery query, CancellationToken cancellationToken)
    {
        var count = await listings.CountAsync(cancellationToken);
        var offset = ((long)query.Page - 1) * query.PageSize;
        if (offset >= count)
        {
            return new ListingPage([], query.Page, query.PageSize, count);
        }

        var items = await listings.OrderByDescending(listing => listing.CreatedAt)
            .ThenByDescending(listing => listing.Id)
            .Skip((int)offset)
            .Take(query.PageSize)
            .Select(ProjectListing)
            .ToListAsync(cancellationToken);
        return new ListingPage(await MarkOnLoanAsync(items, cancellationToken), query.Page, query.PageSize, count);
    }

    private async Task<IReadOnlyList<ListingResponse>> MarkOnLoanAsync(
        IReadOnlyList<ListingResponse> items, CancellationToken cancellationToken)
    {
        var ids = items.Where(item => item.ListingType == ListingType.Borrow && item.Status != ListingStatus.Archived)
            .Select(item => item.Id).ToArray();
        if (ids.Length == 0) return items;
        var onLoan = (await context.BorrowingTransactions.AsNoTracking()
            .Where(transaction => ids.Contains(transaction.ListingId) &&
                ((transaction.Status == BorrowingTransactionStatus.Reserved &&
                  transaction.OwnerHandoverConfirmedAt != null) ||
                 transaction.Status == BorrowingTransactionStatus.Active ||
                 transaction.Status == BorrowingTransactionStatus.ReturnPending))
            .Select(transaction => transaction.ListingId).Distinct().ToListAsync(cancellationToken)).ToHashSet();
        return items.Select(item => item with { IsOnLoan = onLoan.Contains(item.Id) }).ToArray();
    }

    private Task<ItemListing?> FindOwnedListingAsync(Guid ownerId, Guid id, CancellationToken cancellationToken)
    {
        return context.ItemListings.Include(listing => listing.Photo).SingleOrDefaultAsync(
            listing => listing.Id == id && listing.OwnerId == ownerId, cancellationToken);
    }

    private Task<ItemCategory?> FindCategoryAsync(Guid id, CancellationToken cancellationToken)
    {
        return context.ItemCategories.SingleOrDefaultAsync(category => category.Id == id && category.IsActive,
            cancellationToken);
    }

    private static void ApplyRequest(ItemListing listing, ItemCategory category, ListingRequest request, DateTimeOffset now)
    {
        listing.Category = category;
        listing.CategoryId = category.Id;
        listing.Title = request.Title.Trim();
        listing.Description = request.Description.Trim();
        listing.Condition = request.Condition;
        listing.ListingType = request.ListingType;
        listing.Status = request.IsAvailable ? ListingStatus.Available : ListingStatus.Unavailable;
        listing.City = request.City.Trim();
        listing.UpdatedAt = now;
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
    }

    private static string EscapeLikePattern(string value) => value
        .Replace("\\", "\\\\", StringComparison.Ordinal)
        .Replace("%", "\\%", StringComparison.Ordinal)
        .Replace("_", "\\_", StringComparison.Ordinal);
}
