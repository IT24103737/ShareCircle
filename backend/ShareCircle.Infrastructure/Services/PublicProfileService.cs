using Microsoft.EntityFrameworkCore;
using ShareCircle.Application.DTOs.Profiles;
using ShareCircle.Application.Interfaces;
using ShareCircle.Domain.Enums;
using ShareCircle.Infrastructure.Persistence;

namespace ShareCircle.Infrastructure.Services;

internal sealed class PublicProfileService(ApplicationDbContext context) : IPublicProfileService
{
    public async Task<PublicProfileResponse?> GetAsync(Guid userId, CancellationToken cancellationToken)
    {
        var profile = await context.Users.AsNoTracking()
            .Where(user => user.Id == userId && user.IsActive && user.EmailConfirmed && user.PhoneNumberConfirmed)
            .Select(user => new PublicProfileResponse(
                user.Id,
                user.PublicDisplayName ?? "ShareCircle member",
                user.PublicBio,
                user.PublicCity,
                user.CreatedAt,
                context.ItemListings.Count(listing => listing.OwnerId == user.Id &&
                    !listing.IsModerated && listing.Status != ListingStatus.Archived && listing.Category.IsActive),
                0, 0, null))
            .SingleOrDefaultAsync(cancellationToken);
        if (profile is null) return null;

        var loans = await context.BorrowRequests.CountAsync(item => item.Status == BorrowRequestStatus.Completed &&
            (item.BorrowerId == userId || item.Listing.OwnerId == userId), cancellationToken);
        var donations = await context.DonationRequests.CountAsync(item => item.Status == DonationRequestStatus.Completed &&
            (item.RecipientId == userId || item.Listing.OwnerId == userId), cancellationToken);
        var exchanges = await context.ExchangeRequests.CountAsync(item => item.Status == ExchangeRequestStatus.Completed &&
            (item.RequesterId == userId || item.RequestedListing.OwnerId == userId), cancellationToken);
        var ratings = await context.MemberReviews.AsNoTracking().Where(item => item.ReviewedUserId == userId)
            .GroupBy(_ => 1).Select(group => new { Count = group.Count(), Average = group.Average(item => (double)item.Rating) })
            .SingleOrDefaultAsync(cancellationToken);
        var completed = loans + donations + exchanges;
        // Reviews have limited weight until several independent transactions have been rated.
        var score = completed == 0 ? (int?)null : Math.Clamp(50 + Math.Min(20, completed * 4) +
            (int)Math.Round(((ratings?.Average ?? 3) - 3) * 15 * Math.Min(1d, (ratings?.Count ?? 0) / 3d)), 0, 100);
        return profile with { CompletedHandovers = completed, ReviewCount = ratings?.Count ?? 0, TrustScore = score };
    }

    public async Task<PublicProfileResponse?> UpdateAsync(Guid userId, PublicProfileRequest request, CancellationToken cancellationToken)
    {
        var user = await context.Users.SingleOrDefaultAsync(account =>
            account.Id == userId && account.IsActive && account.EmailConfirmed && account.PhoneNumberConfirmed,
            cancellationToken);
        if (user is null) return null;

        user.PublicDisplayName = Normalize(request.DisplayName);
        user.PublicBio = Normalize(request.Bio);
        user.PublicCity = Normalize(request.City);
        user.UpdatedAt = DateTime.UtcNow;
        await context.SaveChangesAsync(cancellationToken);
        return await GetAsync(userId, cancellationToken);
    }

    private static string? Normalize(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }
}
