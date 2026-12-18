using ShareCircle.Application.DTOs.Borrowing;

namespace ShareCircle.Application.Interfaces;

public interface IBorrowHandoverQrService
{
    Task<BorrowHandoverQr?> IssueAsync(Guid ownerId, Guid requestId, CancellationToken cancellationToken);
    Task<BorrowWriteResult> RedeemAsync(Guid borrowerId, Guid requestId, string token, CancellationToken cancellationToken);
    Task<BorrowHandoverQr?> IssueReturnAsync(Guid borrowerId, Guid requestId, CancellationToken cancellationToken);
    Task<BorrowWriteResult> RedeemReturnAsync(Guid ownerId, Guid requestId, string token, CancellationToken cancellationToken);
}
