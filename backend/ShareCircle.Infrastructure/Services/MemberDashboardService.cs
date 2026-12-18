using Microsoft.EntityFrameworkCore;
using ShareCircle.Application.DTOs.Profiles;
using ShareCircle.Application.Interfaces;
using ShareCircle.Domain.Enums;
using ShareCircle.Infrastructure.Persistence;

namespace ShareCircle.Infrastructure.Services;

internal sealed class MemberDashboardService(ApplicationDbContext context) : IMemberDashboardService
{
    public async Task<MemberDashboardResponse> GetAsync(Guid memberId, CancellationToken cancellationToken)
    {
        var listings = context.ItemListings.AsNoTracking().Where(item => item.OwnerId == memberId);
        var active = await listings.CountAsync(item => item.Status != ListingStatus.Archived, cancellationToken);
        var archived = await listings.CountAsync(item => item.Status == ListingStatus.Archived, cancellationToken);
        var incomingBorrowing = await context.BorrowRequests.AsNoTracking().CountAsync(item =>
            item.Listing.OwnerId == memberId && item.Status == BorrowRequestStatus.Pending, cancellationToken);
        var incomingDonations = await context.DonationRequests.AsNoTracking().CountAsync(item =>
            item.Listing.OwnerId == memberId && item.Status == DonationRequestStatus.Pending, cancellationToken);
        var incomingExchanges = await context.ExchangeRequests.AsNoTracking().CountAsync(item =>
            item.RequestedListing.OwnerId == memberId && item.Status == ExchangeRequestStatus.Pending, cancellationToken);
        var outgoingBorrowing = await context.BorrowRequests.AsNoTracking().CountAsync(item =>
            item.BorrowerId == memberId && (item.Status == BorrowRequestStatus.Pending || item.Status == BorrowRequestStatus.Approved),
            cancellationToken);
        var outgoingDonations = await context.DonationRequests.AsNoTracking().CountAsync(item =>
            item.RecipientId == memberId && (item.Status == DonationRequestStatus.Pending || item.Status == DonationRequestStatus.Approved),
            cancellationToken);
        var outgoingExchanges = await context.ExchangeRequests.AsNoTracking().CountAsync(item =>
            item.RequesterId == memberId && (item.Status == ExchangeRequestStatus.Pending || item.Status == ExchangeRequestStatus.Approved),
            cancellationToken);
        var completedBorrowing = await context.BorrowRequests.AsNoTracking().CountAsync(item =>
            item.Status == BorrowRequestStatus.Completed &&
            (item.BorrowerId == memberId || item.Listing.OwnerId == memberId), cancellationToken);
        var completedDonations = await context.DonationRequests.AsNoTracking().CountAsync(item =>
            item.Status == DonationRequestStatus.Completed &&
            (item.RecipientId == memberId || item.Listing.OwnerId == memberId), cancellationToken);
        var completedExchanges = await context.ExchangeRequests.AsNoTracking().CountAsync(item =>
            item.Status == ExchangeRequestStatus.Completed &&
            (item.RequesterId == memberId || item.RequestedListing.OwnerId == memberId), cancellationToken);
        var unreadMessages = await context.MemberNotifications.AsNoTracking().CountAsync(item =>
            item.RecipientId == memberId && item.Category == NotificationCategory.Messages && item.ReadAt == null,
            cancellationToken);
        return new MemberDashboardResponse(active, archived, incomingBorrowing, incomingDonations,
            incomingExchanges, outgoingBorrowing + outgoingDonations + outgoingExchanges,
            completedBorrowing + completedDonations + completedExchanges, unreadMessages,
            completedBorrowing, completedDonations, completedExchanges);
    }
}
