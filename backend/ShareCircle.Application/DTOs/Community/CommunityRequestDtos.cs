using System.ComponentModel.DataAnnotations;

namespace ShareCircle.Application.DTOs.Community;

public sealed class CommunityRequestInput
{
    public Guid CategoryId { get; set; }
    [Required, StringLength(120, MinimumLength = 5)]
    public string Title { get; set; } = string.Empty;
    [Required, StringLength(1000, MinimumLength = 10)]
    public string Description { get; set; } = string.Empty;
    [Required, StringLength(100, MinimumLength = 2)]
    public string City { get; set; } = string.Empty;
}

public sealed class CommunityRequestQuery
{
    [Range(1, 10000)] public int Page { get; set; } = 1;
    [Range(1, 100)] public int PageSize { get; set; } = 20;
    [StringLength(120)] public string? Search { get; set; }
    public Guid? CategoryId { get; set; }
    [StringLength(100)] public string? City { get; set; }
}

public sealed record CommunityRequestResponse(Guid Id, Guid RequesterId, string RequesterName,
    Guid CategoryId, string CategoryName, string Title, string Description, string City,
    bool IsClosed, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, bool IsModerated);
public sealed record CommunityRequestPage(IReadOnlyList<CommunityRequestResponse> Items,
    int Page, int PageSize, int TotalCount);
public enum CommunityRequestWriteStatus { Saved, Invalid, NotFound, Conflict }
public sealed record CommunityRequestWriteResult(CommunityRequestWriteStatus Status,
    CommunityRequestResponse? Request = null);
public sealed class CommunityOfferInput
{
    public Guid ListingId { get; set; }
    [Required, StringLength(700, MinimumLength = 10)]
    public string Message { get; set; } = string.Empty;
}
public sealed record CommunityOfferResult(CommunityRequestWriteStatus Status, Guid? ThreadId = null);
public sealed record CommunityOfferResponse(Guid Id, Guid RequestId, string RequestTitle,
    Guid ListingId, string ListingTitle, Guid ThreadId, DateTimeOffset CreatedAt);
