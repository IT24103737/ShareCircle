namespace ShareCircle.Application.DTOs.Profiles;

public sealed record AdminDashboardResponse(
    int RegisteredAccounts,
    int VerifiedActiveAccounts,
    int AvailableListings,
    int ArchivedListings,
    int CompletedLoans,
    int CompletedDonations,
    int CompletedExchanges,
    int PublishedReviews);
