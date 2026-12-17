using Microsoft.EntityFrameworkCore;
using ShareCircle.Application.DTOs.Profiles;
using ShareCircle.Application.Interfaces;
using ShareCircle.Domain.Enums;
using ShareCircle.Infrastructure.Persistence;

namespace ShareCircle.Infrastructure.Services;

internal sealed class AdminDashboardService(ApplicationDbContext context) : IAdminDashboardService
{
    public async Task<AdminStatisticPage?> DetailAsync(string category, int page, CancellationToken cancellationToken)
    {
        IQueryable<AdminStatisticRow> rows = category switch
        {
            "registered-accounts" => context.Users.OrderBy(user => user.Id).Select(user => new AdminStatisticRow(user.Id,
                user.PublicDisplayName ?? ((user.FirstName + " " + user.LastName).Trim() == "" ? "Member " + user.Id.ToString().Substring(0, 8) : (user.FirstName + " " + user.LastName).Trim()), user.IsActive ? "Active" : "Suspended")),
            "verified-accounts" => context.Users.Where(user => user.IsActive && user.EmailConfirmed && user.PhoneNumberConfirmed)
                .OrderBy(user => user.Id)
                .Select(user => new AdminStatisticRow(user.Id, user.PublicDisplayName ?? ((user.FirstName + " " + user.LastName).Trim() == "" ? "Member " + user.Id.ToString().Substring(0, 8) : (user.FirstName + " " + user.LastName).Trim()), "Verified active member")),
            "available-listings" => context.ItemListings.Where(item => !item.IsModerated && item.Status == ListingStatus.Available &&
                item.Category.IsActive && context.Users.Any(owner => owner.Id == item.OwnerId && owner.IsActive &&
                    owner.EmailConfirmed && owner.PhoneNumberConfirmed)).OrderBy(item => item.Id)
                .Select(item => new AdminStatisticRow(item.Id, item.Title, item.City)),
            "archived-listings" => context.ItemListings.Where(item => item.Status == ListingStatus.Archived).OrderBy(item => item.Id)
                .Select(item => new AdminStatisticRow(item.Id, item.Title, "Archived")),
            "completed-loans" => context.BorrowRequests.Where(item => item.Status == BorrowRequestStatus.Completed).OrderBy(item => item.Id)
                .Select(item => new AdminStatisticRow(item.Id, item.Listing.Title, "Completed borrowing")),
            "completed-donations" => context.DonationRequests.Where(item => item.Status == DonationRequestStatus.Completed).OrderBy(item => item.Id)
                .Select(item => new AdminStatisticRow(item.Id, item.Listing.Title, "Completed donation")),
            "completed-exchanges" => context.ExchangeRequests.Where(item => item.Status == ExchangeRequestStatus.Completed).OrderBy(item => item.Id)
                .Select(item => new AdminStatisticRow(item.Id, item.RequestedListing.Title, "Completed exchange")),
            "published-reviews" => context.MemberReviews.Where(review => context.Users.Any(member =>
                    member.Id == review.ReviewedUserId && member.IsActive && member.EmailConfirmed && member.PhoneNumberConfirmed))
                .OrderBy(review => review.Id)
                .Select(review => new AdminStatisticRow(review.Id,
                    context.Users.Where(member => member.Id == review.ReviewedUserId)
                        .Select(member => member.PublicDisplayName).FirstOrDefault() ?? "ShareCircle member",
                    review.Rating + " / 5")),
            _ => null!
        };
        if (rows is null) return null;
        var count = await rows.CountAsync(cancellationToken);
        var items = await rows.Skip((page - 1) * 20).Take(20).ToListAsync(cancellationToken);
        return new AdminStatisticPage(items, page, count);
    }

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
