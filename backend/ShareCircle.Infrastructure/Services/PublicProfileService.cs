using Microsoft.EntityFrameworkCore;
using ShareCircle.Application.DTOs.Profiles;
using ShareCircle.Application.Interfaces;
using ShareCircle.Domain.Enums;
using ShareCircle.Infrastructure.Persistence;

namespace ShareCircle.Infrastructure.Services;

internal sealed class PublicProfileService(ApplicationDbContext context) : IPublicProfileService
{
    public Task<PublicProfileResponse?> GetAsync(Guid userId, CancellationToken cancellationToken)
    {
        return context.Users.AsNoTracking()
            .Where(user => user.Id == userId && user.IsActive && user.EmailConfirmed && user.PhoneNumberConfirmed)
            .Select(user => new PublicProfileResponse(
                user.Id,
                user.PublicDisplayName ?? "ShareCircle member",
                user.PublicBio,
                user.PublicCity,
                user.CreatedAt,
                context.ItemListings.Count(listing => listing.OwnerId == user.Id &&
                    !listing.IsModerated && listing.Status != ListingStatus.Archived && listing.Category.IsActive)))
            .SingleOrDefaultAsync(cancellationToken);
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
