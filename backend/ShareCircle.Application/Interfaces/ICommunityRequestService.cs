using ShareCircle.Application.DTOs.Community;

namespace ShareCircle.Application.Interfaces;

public interface ICommunityRequestService
{
    Task<CommunityRequestPage> BrowseAsync(CommunityRequestQuery query, CancellationToken cancellationToken);
    Task<CommunityRequestPage> MineAsync(Guid requesterId, CommunityRequestQuery query, CancellationToken cancellationToken);
    Task<CommunityRequestWriteResult> CreateAsync(Guid requesterId, CommunityRequestInput input, CancellationToken cancellationToken);
    Task<CommunityRequestWriteResult> SetClosedAsync(Guid requesterId, Guid id, bool isClosed, CancellationToken cancellationToken);
    Task<CommunityOfferResult> OfferAsync(Guid memberId, Guid requestId, CommunityOfferInput input,
        CancellationToken cancellationToken);
    Task<IReadOnlyList<CommunityOfferResponse>> MyOffersAsync(Guid memberId, CancellationToken cancellationToken);
    Task<CommunityRequestWriteStatus> WithdrawOfferAsync(Guid memberId, Guid offerId, CancellationToken cancellationToken);
}
