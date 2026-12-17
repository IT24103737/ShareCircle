using Microsoft.EntityFrameworkCore;
using Npgsql;
using ShareCircle.Application.DTOs.Profiles;
using ShareCircle.Application.Interfaces;
using ShareCircle.Domain.Entities;
using ShareCircle.Domain.Enums;
using ShareCircle.Infrastructure.Persistence;

namespace ShareCircle.Infrastructure.Services;

internal sealed class ReviewService(ApplicationDbContext context) : IReviewService
{
    public async Task<ReviewWriteResult> CreateAsync(Guid reviewerId, CreateReviewRequest request,
        CancellationToken cancellationToken)
    {
        var opportunities = await GetOpportunitiesAsync(reviewerId, cancellationToken);
        var opportunity = opportunities.SingleOrDefault(item => item.TransactionType == request.TransactionType &&
            item.TransactionId == request.TransactionId);
        if (opportunity is null) return new ReviewWriteResult(ReviewWriteStatus.NotEligible);
        var review = new MemberReview
        {
            ReviewerId = reviewerId, ReviewedUserId = opportunity.ReviewedUserId,
            TransactionType = request.TransactionType, TransactionId = request.TransactionId,
            Rating = request.Rating, Comment = string.IsNullOrWhiteSpace(request.Comment) ? null : request.Comment.Trim(),
            CreatedAt = DateTimeOffset.UtcNow
        };
        context.MemberReviews.Add(review);
        try { await context.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateException error) when (error.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation })
        { return new ReviewWriteResult(ReviewWriteStatus.AlreadyReviewed); }
        var name = await context.Users.AsNoTracking().Where(user => user.Id == reviewerId)
            .Select(user => user.PublicDisplayName).SingleAsync(cancellationToken);
        return new ReviewWriteResult(ReviewWriteStatus.Saved, new MemberReviewResponse(review.Id,
            reviewerId, name ?? "ShareCircle member", review.ReviewedUserId, review.TransactionType,
            review.TransactionId, review.Rating, review.Comment, review.CreatedAt));
    }

    public async Task<MemberReviewPage> GetPublicAsync(Guid userId, int page,
        CancellationToken cancellationToken)
    {
        page = Math.Clamp(page, 1, 10000);
        var reviews = context.MemberReviews.AsNoTracking().Where(review => review.ReviewedUserId == userId &&
            context.Users.Any(user => user.Id == userId && user.IsActive && user.EmailConfirmed && user.PhoneNumberConfirmed));
        var count = await reviews.CountAsync(cancellationToken);
        var average = count == 0 ? (double?)null : await reviews.AverageAsync(review => (double)review.Rating, cancellationToken);
        var rows = await reviews.OrderByDescending(review => review.CreatedAt).ThenByDescending(review => review.Id)
            .Skip((page - 1) * 20).Take(20)
            .Select(review => new { review.Id, review.ReviewerId, review.ReviewedUserId,
                review.TransactionType, review.TransactionId, review.Rating, review.Comment, review.CreatedAt,
                Name = context.Users.Where(user => user.Id == review.ReviewerId)
                    .Select(user => user.PublicDisplayName).FirstOrDefault() }).ToListAsync(cancellationToken);
        return new MemberReviewPage(rows.Select(row => new MemberReviewResponse(row.Id, row.ReviewerId,
            row.Name ?? "ShareCircle member", row.ReviewedUserId, row.TransactionType, row.TransactionId,
            row.Rating, row.Comment, row.CreatedAt)).ToArray(), page, 20, count, average);
    }

    public async Task<IReadOnlyList<ReviewOpportunity>> GetOpportunitiesAsync(Guid reviewerId,
        CancellationToken cancellationToken)
    {
        var borrowing = await context.BorrowRequests.AsNoTracking()
            .Where(item => item.Status == BorrowRequestStatus.Completed &&
                (item.BorrowerId == reviewerId || item.Listing.OwnerId == reviewerId))
            .Select(item => new { item.Id, OtherId = item.BorrowerId == reviewerId ? item.Listing.OwnerId : item.BorrowerId,
                ItemTitle = item.Listing.Title }).ToListAsync(cancellationToken);
        var donations = await context.DonationRequests.AsNoTracking()
            .Where(item => item.Status == DonationRequestStatus.Completed &&
                (item.RecipientId == reviewerId || item.Listing.OwnerId == reviewerId))
            .Select(item => new { item.Id, OtherId = item.RecipientId == reviewerId ? item.Listing.OwnerId : item.RecipientId,
                ItemTitle = item.Listing.Title }).ToListAsync(cancellationToken);
        var exchanges = await context.ExchangeRequests.AsNoTracking()
            .Where(item => item.Status == ExchangeRequestStatus.Completed &&
                (item.RequesterId == reviewerId || item.RequestedListing.OwnerId == reviewerId))
            .Select(item => new { item.Id, OtherId = item.RequesterId == reviewerId ? item.RequestedListing.OwnerId : item.RequesterId,
                ItemTitle = item.RequestedListing.Title }).ToListAsync(cancellationToken);
        var candidates = borrowing.Select(item => (Type: "Borrowing", item.Id, item.OtherId, item.ItemTitle))
            .Concat(donations.Select(item => (Type: "Donation", item.Id, item.OtherId, item.ItemTitle)))
            .Concat(exchanges.Select(item => (Type: "Exchange", item.Id, item.OtherId, item.ItemTitle)))
            .Where(item => item.OtherId != reviewerId).ToArray();
        var reviewed = await context.MemberReviews.AsNoTracking().Where(item => item.ReviewerId == reviewerId)
            .Select(item => new { item.TransactionType, item.TransactionId }).ToListAsync(cancellationToken);
        var reviewedKeys = reviewed.Select(item => (item.TransactionType, item.TransactionId)).ToHashSet();
        var ids = candidates.Select(item => item.OtherId).Distinct().ToArray();
        var names = await context.Users.AsNoTracking().Where(user => ids.Contains(user.Id) && user.IsActive &&
            user.EmailConfirmed && user.PhoneNumberConfirmed)
            .Select(user => new { user.Id, Name = user.PublicDisplayName ?? "ShareCircle member" })
            .ToDictionaryAsync(user => user.Id, user => user.Name, cancellationToken);
        return candidates.Where(item => !reviewedKeys.Contains((item.Type, item.Id)) && names.ContainsKey(item.OtherId))
            .Select(item => new ReviewOpportunity(item.Type, item.Id, item.OtherId, names[item.OtherId], item.ItemTitle))
            .ToArray();
    }
}
