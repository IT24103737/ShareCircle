namespace ShareCircle.Application.DTOs.Profiles;

public sealed record MemberDashboardResponse(
    int ActiveListings, int ArchivedListings,
    int IncomingBorrowing, int IncomingDonations, int IncomingExchanges,
    int OutgoingRequests, int CompletedHandovers, int UnreadMessages,
    int CompletedBorrowing, int CompletedDonations, int CompletedExchanges);
