using Microsoft.EntityFrameworkCore;
using ShareCircle.Application.DTOs.Profiles;
using ShareCircle.Application.Interfaces;
using ShareCircle.Domain.Enums;
using ShareCircle.Infrastructure.Persistence;

namespace ShareCircle.Infrastructure.Services;

internal sealed class AdminDashboardService(ApplicationDbContext context) : IAdminDashboardService
{
    public async Task<AdminDashboardResponse> GetAsync(CancellationToken cancellationToken)
    {
        var registered = await context.Users.CountAsync(cancellationToken);
        var verified = await context.Users.CountAsync(user =>
            user.IsActive && user.EmailConfirmed && user.PhoneNumberConfirmed, cancellationToken);
        var available = await context.ItemListings.CountAsync(item => !item.IsModerated && item.Status == ListingStatus.Available &&
            item.Category.IsActive && context.Users.Any(owner => owner.Id == item.OwnerId &&
                owner.IsActive && owner.EmailConfirmed && owner.PhoneNumberConfirmed), cancellationToken);
        var archived = await context.ItemListings.CountAsync(item =>
            item.Status == ListingStatus.Archived, cancellationToken);
        var loans = await context.BorrowRequests.CountAsync(request =>
            request.Status == BorrowRequestStatus.Completed, cancellationToken);
        var donations = await context.DonationRequests.CountAsync(request =>
            request.Status == DonationRequestStatus.Completed, cancellationToken);
        var exchanges = await context.ExchangeRequests.CountAsync(request =>
            request.Status == ExchangeRequestStatus.Completed, cancellationToken);
        var reviews = await context.MemberReviews.CountAsync(review =>
            context.Users.Any(member => member.Id == review.ReviewedUserId &&
                member.IsActive && member.EmailConfirmed && member.PhoneNumberConfirmed), cancellationToken);
        return new AdminDashboardResponse(registered, verified, available, archived, loans, donations, exchanges, reviews);
    }
}
