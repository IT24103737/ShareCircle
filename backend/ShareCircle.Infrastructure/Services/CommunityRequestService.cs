using Microsoft.EntityFrameworkCore;
using ShareCircle.Application.DTOs.Community;
using ShareCircle.Application.Interfaces;
using ShareCircle.Domain.Entities;
using ShareCircle.Infrastructure.Persistence;

namespace ShareCircle.Infrastructure.Services;

internal sealed class CommunityRequestService(ApplicationDbContext context) : ICommunityRequestService
{
    public Task<CommunityRequestPage> BrowseAsync(CommunityRequestQuery query, CancellationToken cancellationToken)
    {
        var items = context.CommunityItemRequests.AsNoTracking().Where(item => !item.IsClosed &&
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
            item.IsClosed = isClosed;
            item.UpdatedAt = DateTimeOffset.UtcNow;
            try { await context.SaveChangesAsync(cancellationToken); }
            catch (DbUpdateConcurrencyException)
            { return new CommunityRequestWriteResult(CommunityRequestWriteStatus.Conflict); }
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
            item.IsClosed, item.CreatedAt, item.UpdatedAt));

    private static string EscapeLike(string value) => value.Replace("\\", "\\\\")
        .Replace("%", "\\%").Replace("_", "\\_");
}
