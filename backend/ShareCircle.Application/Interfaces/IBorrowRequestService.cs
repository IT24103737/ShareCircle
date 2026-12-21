using ShareCircle.Application.DTOs.Borrowing;
using ShareCircle.Application.DTOs.Items;

namespace ShareCircle.Application.Interfaces;

public interface IBorrowRequestService
{
    Task<BorrowWriteResult> CreateAsync(Guid borrowerId, CreateBorrowRequest request, CancellationToken cancellationToken);

    Task<BorrowRequestPage> GetOutgoingAsync(Guid borrowerId, ListingPageQuery query, CancellationToken cancellationToken);

    Task<BorrowRequestPage> GetIncomingAsync(Guid ownerId, ListingPageQuery query, CancellationToken cancellationToken);

    Task<byte[]?> GetPhotoAsync(Guid participantId, Guid requestId, CancellationToken cancellationToken);

    Task<BorrowWriteResult> ApproveAsync(Guid ownerId, Guid requestId, CancellationToken cancellationToken);

    Task<BorrowWriteResult> DeclineAsync(Guid ownerId, Guid requestId, CancellationToken cancellationToken);

    Task<BorrowWriteResult> CancelAsync(Guid participantId, Guid requestId, CancellationToken cancellationToken);

    Task<BorrowWriteResult> ConfirmOwnerHandoverAsync(Guid ownerId, Guid requestId, CancellationToken cancellationToken);

    Task<BorrowWriteResult> ConfirmBorrowerReceiptAsync(Guid borrowerId, Guid requestId, CancellationToken cancellationToken);

    Task<BorrowWriteResult> RequestReturnAsync(Guid borrowerId, Guid requestId, CancellationToken cancellationToken);

    Task<BorrowWriteResult> ConfirmReturnAsync(Guid ownerId, Guid requestId, CancellationToken cancellationToken);

    Task<BorrowWriteResult> ReportReturnConditionAsync(Guid ownerId, Guid requestId,
        ReturnConditionInput input, CancellationToken cancellationToken);
    Task<BorrowWriteResult> ReportBorrowerReturnConditionAsync(Guid borrowerId, Guid requestId,
        ReturnConditionInput input, CancellationToken cancellationToken);
}
