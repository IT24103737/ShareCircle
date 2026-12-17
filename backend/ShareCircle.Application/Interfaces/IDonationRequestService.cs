using ShareCircle.Application.DTOs.Donations;
using ShareCircle.Application.DTOs.Items;

namespace ShareCircle.Application.Interfaces;

public interface IDonationRequestService
{
    Task<DonationWriteResult> CreateAsync(Guid recipientId, Guid listingId, CancellationToken cancellationToken);
    Task<DonationRequestPage> GetOutgoingAsync(Guid recipientId, ListingPageQuery query, CancellationToken cancellationToken);
    Task<DonationRequestPage> GetIncomingAsync(Guid ownerId, ListingPageQuery query, CancellationToken cancellationToken);
    Task<DonationWriteResult> ApproveAsync(Guid ownerId, Guid requestId, CancellationToken cancellationToken);
    Task<DonationWriteResult> DeclineAsync(Guid ownerId, Guid requestId, CancellationToken cancellationToken);
    Task<DonationWriteResult> CancelAsync(Guid participantId, Guid requestId, CancellationToken cancellationToken);
    Task<DonationWriteResult> ConfirmHandoverAsync(Guid ownerId, Guid requestId, CancellationToken cancellationToken);
    Task<DonationWriteResult> ConfirmReceiptAsync(Guid recipientId, Guid requestId, CancellationToken cancellationToken);
}
