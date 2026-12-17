using System.ComponentModel.DataAnnotations;

namespace ShareCircle.Application.DTOs.Profiles;

public sealed class CreateReviewRequest
{
    [Required, RegularExpression("Borrowing|Donation|Exchange")]
    public string TransactionType { get; init; } = string.Empty;
    [Required]
    public Guid TransactionId { get; init; }
    [Range(1, 5)]
    public byte Rating { get; init; }
    [StringLength(500)]
    public string? Comment { get; init; }
}

public sealed record MemberReviewResponse(Guid Id, Guid ReviewerId, string ReviewerName,
    Guid ReviewedUserId, string TransactionType, Guid TransactionId, byte Rating,
    string? Comment, DateTimeOffset CreatedAt);
public sealed record MemberReviewPage(IReadOnlyList<MemberReviewResponse> Items, int Page,
    int PageSize, int TotalCount, double? AverageRating);
public sealed record ReviewOpportunity(string TransactionType, Guid TransactionId,
    Guid ReviewedUserId, string MemberName, string ItemTitle);
public enum ReviewWriteStatus { Saved, NotEligible, AlreadyReviewed }
public sealed record ReviewWriteResult(ReviewWriteStatus Status, MemberReviewResponse? Review = null);
