namespace ShareCircle.Application.DTOs.Profiles;

public sealed record PublicProfileResponse(
    Guid UserId,
    string DisplayName,
    string? Bio,
    string? City,
    DateTime MemberSince,
    int PublicListingCount);
