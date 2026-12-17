using ShareCircle.Application.DTOs.Borrowing;
using ShareCircle.Application.DTOs.Items;

namespace ShareCircle.Application.Interfaces;

public interface IBorrowRequestService
{
    Task<BorrowWriteResult> CreateAsync(Guid borrowerId, CreateBorrowRequest request, CancellationToken cancellationToken);

    Task<BorrowRequestPage> GetOutgoingAsync(Guid borrowerId, ListingPageQuery query, CancellationToken cancellationToken);

    Task<BorrowRequestPage> GetIncomingAsync(Guid ownerId, ListingPageQuery query, CancellationToken cancellationToken);

    Task<BorrowWriteResult> ApproveAsync(Guid ownerId, Guid requestId, CancellationToken cancellationToken);

    Task<BorrowWriteResult> DeclineAsync(Guid ownerId, Guid requestId, CancellationToken cancellationToken);

    Task<BorrowWriteResult> CancelAsync(Guid participantId, Guid requestId, CancellationToken cancellationToken);
}
