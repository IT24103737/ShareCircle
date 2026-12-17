using ShareCircle.Application.DTOs.Profiles;

namespace ShareCircle.Application.Interfaces;

public interface IReviewService
{
    Task<ReviewWriteResult> CreateAsync(Guid reviewerId, CreateReviewRequest request, CancellationToken cancellationToken);
    Task<MemberReviewPage> GetPublicAsync(Guid userId, int page, CancellationToken cancellationToken);
    Task<IReadOnlyList<ReviewOpportunity>> GetOpportunitiesAsync(Guid reviewerId, CancellationToken cancellationToken);
}
