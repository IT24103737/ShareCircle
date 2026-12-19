using Microsoft.EntityFrameworkCore;
using ShareCircle.Application.DTOs.Community;
using ShareCircle.Application.Interfaces;
using ShareCircle.Domain.Entities;
using ShareCircle.Domain.Enums;
using ShareCircle.Application.DTOs.Messages;
using ShareCircle.Infrastructure.Persistence;
using Npgsql;

namespace ShareCircle.Infrastructure.Services;

internal sealed class CommunityRequestService(ApplicationDbContext context, IMessageService messages) : ICommunityRequestService
{
    public async Task<IReadOnlyList<CommunityOfferResponse>> MyOffersAsync(Guid memberId,
        CancellationToken cancellationToken) => await context.CommunityOffers.AsNoTracking()
            .Where(item => item.OffererId == memberId && item.WithdrawnAt == null && !item.Request.IsClosed)
            .OrderByDescending(item => item.CreatedAt)
            .Select(item => new CommunityOfferResponse(item.Id, item.RequestId, item.Request.Title,
                item.ListingId, item.Listing.Title, item.ThreadId, item.CreatedAt))
            .ToListAsync(cancellationToken);

    public async Task<CommunityRequestWriteStatus> WithdrawOfferAsync(Guid memberId, Guid offerId,
        CancellationToken cancellationToken)
    {
        var offer = await context.CommunityOffers.SingleOrDefaultAsync(item => item.Id == offerId &&
            item.OffererId == memberId && item.WithdrawnAt == null, cancellationToken);
        if (offer is null) return CommunityRequestWriteStatus.NotFound;
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        offer.WithdrawnAt = DateTimeOffset.UtcNow;
        var notice = await messages.SendAsync(memberId, offer.ThreadId,
            "I withdrew my offer for this community request.", cancellationToken);
        if (notice.Status != MessageWriteStatus.Saved) return CommunityRequestWriteStatus.Conflict;
        try { await context.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateConcurrencyException) { return CommunityRequestWriteStatus.Conflict; }
        await transaction.CommitAsync(cancellationToken);
        return CommunityRequestWriteStatus.Saved;
    }

    public async Task<CommunityOfferResult> OfferAsync(Guid memberId, Guid requestId,
        CommunityOfferInput input, CancellationToken cancellationToken)
    {
        var note = input.Message?.Trim() ?? string.Empty;
        if (input.ListingId == Guid.Empty || note.Length is < 10 or > 700)
            return new CommunityOfferResult(CommunityRequestWriteStatus.Invalid);
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var request = await context.CommunityItemRequests
            .FromSql($"SELECT \"CommunityItemRequests\".*, \"CommunityItemRequests\".xmin FROM \"CommunityItemRequests\" WHERE \"Id\" = {requestId} FOR UPDATE")
            .ToListAsync(cancellationToken);
        var itemRequest = request.SingleOrDefault();
        if (itemRequest is null) return new CommunityOfferResult(CommunityRequestWriteStatus.NotFound);
        if (itemRequest.IsClosed || itemRequest.IsModerated || !await context.ItemCategories.AnyAsync(item =>
            item.Id == itemRequest.CategoryId && item.IsActive, cancellationToken) ||
            !await context.Users.AnyAsync(user => user.Id == itemRequest.RequesterId && user.IsActive &&
                user.EmailConfirmed && user.PhoneNumberConfirmed, cancellationToken))
            return new CommunityOfferResult(CommunityRequestWriteStatus.NotFound);
        if (itemRequest.RequesterId == memberId) return new CommunityOfferResult(CommunityRequestWriteStatus.Invalid);
        if (await context.CommunityOffers.AnyAsync(item => item.ListingId == input.ListingId &&
            item.WithdrawnAt == null, cancellationToken))
            return new CommunityOfferResult(CommunityRequestWriteStatus.Conflict);
        if (!await context.ItemListings.AnyAsync(item => item.Id == input.ListingId &&
            item.OwnerId == memberId && !item.IsModerated && item.Status == ListingStatus.Available &&
            item.Category.IsActive, cancellationToken))
            return new CommunityOfferResult(CommunityRequestWriteStatus.Invalid);
        if (await context.BorrowingTransactions.AnyAsync(item => item.ListingId == input.ListingId &&
            ((item.Status == BorrowingTransactionStatus.Reserved && item.OwnerHandoverConfirmedAt != null) ||
             item.Status == BorrowingTransactionStatus.Active ||
             item.Status == BorrowingTransactionStatus.ReturnPending), cancellationToken))
            return new CommunityOfferResult(CommunityRequestWriteStatus.Conflict);

        var thread = await messages.StartThreadAsync(itemRequest.RequesterId, input.ListingId, cancellationToken);
        if (thread.Thread is null) return new CommunityOfferResult(CommunityRequestWriteStatus.Conflict);
        var sent = await messages.SendAsync(memberId, thread.Thread.Id,
            $"About your community request '{itemRequest.Title}': {note}", cancellationToken);
        if (sent.Status != MessageWriteStatus.Saved)
            return new CommunityOfferResult(CommunityRequestWriteStatus.Conflict);
        context.CommunityOffers.Add(new CommunityOffer
        {
            RequestId = requestId, ListingId = input.ListingId, OffererId = memberId,
            ThreadId = thread.Thread.Id, CreatedAt = DateTimeOffset.UtcNow
        });
        try { await context.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateException error) when (error.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation })
        { return new CommunityOfferResult(CommunityRequestWriteStatus.Conflict); }
        await transaction.CommitAsync(cancellationToken);
        return new CommunityOfferResult(CommunityRequestWriteStatus.Saved, thread.Thread.Id);
    }

    public Task<CommunityRequestPage> BrowseAsync(CommunityRequestQuery query, CancellationToken cancellationToken)
    {
        var items = context.CommunityItemRequests.AsNoTracking().Where(item => !item.IsClosed && !item.IsModerated &&
            item.Category.IsActive && context.Users.Any(user => user.Id == item.RequesterId &&
                user.IsActive && user.EmailConfirmed && user.PhoneNumberConfirmed));
        return ReadPageAsync(items, query, cancellationToken);
    }

    public Task<CommunityRequestPage> MineAsync(Guid requesterId, CommunityRequestQuery query,
        CancellationToken cancellationToken) => ReadPageAsync(context.CommunityItemRequests.AsNoTracking()
            .Where(item => item.RequesterId == requesterId), query, cancellationToken);

    public async Task<CommunityRequestWriteResult> CreateAsync(Guid requesterId, CommunityRequestInput input,
        CancellationToken cancellationToken)
    {
        var title = input.Title?.Trim() ?? string.Empty;
        var description = input.Description?.Trim() ?? string.Empty;
        var city = input.City?.Trim() ?? string.Empty;
        if (input.CategoryId == Guid.Empty || title.Length is < 5 or > 120 ||
            description.Length is < 10 or > 1000 || city.Length is < 2 or > 100 ||
            !await context.ItemCategories.AnyAsync(category => category.Id == input.CategoryId &&
                category.IsActive, cancellationToken)) return new CommunityRequestWriteResult(CommunityRequestWriteStatus.Invalid);

        var now = DateTimeOffset.UtcNow;
        var item = new CommunityItemRequest
        {
            RequesterId = requesterId, CategoryId = input.CategoryId, Title = title,
            Description = description, City = city, CreatedAt = now, UpdatedAt = now
        };
        context.CommunityItemRequests.Add(item);
        await context.SaveChangesAsync(cancellationToken);
        return new CommunityRequestWriteResult(CommunityRequestWriteStatus.Saved,
            await GetResponseAsync(item.Id, cancellationToken));
    }

    public async Task<CommunityRequestWriteResult> SetClosedAsync(Guid requesterId, Guid id, bool isClosed,
        CancellationToken cancellationToken)
    {
        var item = await context.CommunityItemRequests.SingleOrDefaultAsync(request =>
            request.Id == id && request.RequesterId == requesterId, cancellationToken);
        if (item is null) return new CommunityRequestWriteResult(CommunityRequestWriteStatus.NotFound);
        if (item.IsClosed != isClosed)
        {
            await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
            item.IsClosed = isClosed;
            item.UpdatedAt = DateTimeOffset.UtcNow;
            if (isClosed) await context.CommunityOffers.Where(offer => offer.RequestId == id &&
                offer.WithdrawnAt == null).ExecuteUpdateAsync(setters => setters
                .SetProperty(offer => offer.WithdrawnAt, item.UpdatedAt), cancellationToken);
            try { await context.SaveChangesAsync(cancellationToken); }
            catch (DbUpdateConcurrencyException)
            { return new CommunityRequestWriteResult(CommunityRequestWriteStatus.Conflict); }
            await transaction.CommitAsync(cancellationToken);
        }
        return new CommunityRequestWriteResult(CommunityRequestWriteStatus.Saved,
            await GetResponseAsync(id, cancellationToken));
    }

    private async Task<CommunityRequestPage> ReadPageAsync(IQueryable<CommunityItemRequest> items,
        CommunityRequestQuery query, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{EscapeLike(query.Search.Trim())}%";
            items = items.Where(item => EF.Functions.ILike(item.Title, pattern, "\\") ||
                EF.Functions.ILike(item.Description, pattern, "\\"));
        }
        if (query.CategoryId is Guid categoryId)
            items = items.Where(item => item.CategoryId == categoryId);
        if (!string.IsNullOrWhiteSpace(query.City))
        {
            var city = EscapeLike(query.City.Trim());
            items = items.Where(item => EF.Functions.ILike(item.City, city, "\\"));
        }
        var count = await items.CountAsync(cancellationToken);
        var rows = await Project(items.OrderByDescending(item => item.CreatedAt).ThenByDescending(item => item.Id)
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize)).ToListAsync(cancellationToken);
        return new CommunityRequestPage(rows, query.Page, query.PageSize, count);
    }

    private Task<CommunityRequestResponse> GetResponseAsync(Guid id, CancellationToken cancellationToken) =>
        Project(context.CommunityItemRequests.AsNoTracking().Where(item => item.Id == id))
            .SingleAsync(cancellationToken);

    private IQueryable<CommunityRequestResponse> Project(IQueryable<CommunityItemRequest> items) =>
        items.Select(item => new CommunityRequestResponse(item.Id, item.RequesterId,
            context.Users.Where(user => user.Id == item.RequesterId)
                .Select(user => user.PublicDisplayName).FirstOrDefault() ?? "ShareCircle member",
            item.CategoryId, item.Category.Name, item.Title, item.Description, item.City,
            item.IsClosed, item.CreatedAt, item.UpdatedAt, item.IsModerated));

    private static string EscapeLike(string value) => value.Replace("\\", "\\\\")
        .Replace("%", "\\%").Replace("_", "\\_");
}
