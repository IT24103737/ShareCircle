using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using ShareCircle.Application.DTOs.Borrowing;
using ShareCircle.Application.Interfaces;
using ShareCircle.Domain.Enums;
using ShareCircle.Infrastructure.Persistence;

namespace ShareCircle.Infrastructure.Services;

internal sealed class BorrowHandoverQrService(
    ApplicationDbContext context, IDataProtectionProvider dataProtection, IBorrowRequestService borrowing)
    : IBorrowHandoverQrService
{
    private readonly ITimeLimitedDataProtector _protector = dataProtection
        .CreateProtector("ShareCircle.BorrowHandoverQr.v1").ToTimeLimitedDataProtector();
    private readonly ITimeLimitedDataProtector _returnProtector = dataProtection
        .CreateProtector("ShareCircle.BorrowReturnQr.v1").ToTimeLimitedDataProtector();

    public async Task<BorrowHandoverQr?> IssueAsync(Guid ownerId, Guid requestId, CancellationToken cancellationToken)
    {
        var eligible = await context.BorrowRequests.AsNoTracking().AnyAsync(item =>
            item.Id == requestId && item.Listing.OwnerId == ownerId && item.Status == BorrowRequestStatus.Approved &&
            item.Transaction != null && item.Transaction.Status == BorrowingTransactionStatus.Reserved &&
            item.Transaction.OwnerHandoverConfirmedAt != null && item.Transaction.BorrowerReceiptConfirmedAt == null,
            cancellationToken);
        if (!eligible) return null;

        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(5);
        var token = _protector.Protect(requestId.ToString("N"), TimeSpan.FromMinutes(5));
        return new BorrowHandoverQr(token, expiresAt);
    }

    public async Task<BorrowWriteResult> RedeemAsync(Guid borrowerId, Guid requestId, string token,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > 4096)
            return new BorrowWriteResult(BorrowWriteStatus.Conflict);
        try
        {
            if (_protector.Unprotect(token) != requestId.ToString("N"))
                return new BorrowWriteResult(BorrowWriteStatus.Conflict);
        }
        catch (System.Security.Cryptography.CryptographicException)
        {
            return new BorrowWriteResult(BorrowWriteStatus.Conflict);
        }
        // The existing transition checks borrower identity and the live request state.
        // Once receipt is confirmed, a replay fails that state check.
        return await borrowing.ConfirmBorrowerReceiptAsync(borrowerId, requestId, cancellationToken);
    }

    public async Task<BorrowHandoverQr?> IssueReturnAsync(Guid borrowerId, Guid requestId,
        CancellationToken cancellationToken)
    {
        var eligible = await context.BorrowRequests.AsNoTracking().AnyAsync(item =>
            item.Id == requestId && item.BorrowerId == borrowerId && item.Status == BorrowRequestStatus.Approved &&
            item.Transaction != null && item.Transaction.Status == BorrowingTransactionStatus.ReturnPending,
            cancellationToken);
        if (!eligible) return null;

        return new BorrowHandoverQr(_returnProtector.Protect(requestId.ToString("N"), TimeSpan.FromMinutes(5)),
            DateTimeOffset.UtcNow.AddMinutes(5));
    }

    public async Task<BorrowWriteResult> RedeemReturnAsync(Guid ownerId, Guid requestId, string token,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > 4096)
            return new BorrowWriteResult(BorrowWriteStatus.Conflict);
        try
        {
            if (_returnProtector.Unprotect(token) != requestId.ToString("N"))
                return new BorrowWriteResult(BorrowWriteStatus.Conflict);
        }
        catch (System.Security.Cryptography.CryptographicException)
        {
            return new BorrowWriteResult(BorrowWriteStatus.Conflict);
        }
        return await borrowing.ConfirmReturnAsync(ownerId, requestId, cancellationToken);
    }
}
