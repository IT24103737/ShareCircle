using ShareCircle.Domain.Enums;

namespace ShareCircle.Domain.Entities;

public sealed class BorrowingTransaction
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid BorrowRequestId { get; init; }
    public BorrowRequest Request { get; set; } = null!;
    public Guid ListingId { get; init; }
    public Guid OwnerId { get; init; }
    public Guid BorrowerId { get; init; }
    public DateOnly StartDate { get; init; }
    public DateOnly EndDate { get; init; }
    public BorrowingTransactionStatus Status { get; private set; } = BorrowingTransactionStatus.Reserved;
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public DateTimeOffset? OwnerHandoverConfirmedAt { get; private set; }
    public DateTimeOffset? BorrowerReceiptConfirmedAt { get; private set; }
    public DateTimeOffset? ReturnRequestedAt { get; private set; }
    public DateTimeOffset? ReturnedAt { get; private set; }
    public ItemCondition? ReturnCondition { get; private set; }
    public string? ReturnConditionNote { get; private set; }
    public DateTimeOffset? ReturnConditionReportedAt { get; private set; }
    public ItemCondition? BorrowerReturnCondition { get; private set; }
    public string? BorrowerReturnConditionNote { get; private set; }
    public DateTimeOffset? BorrowerReturnConditionReportedAt { get; private set; }

    public static BorrowingTransaction Create(BorrowRequest request, DateTimeOffset now) => new()
    {
        BorrowRequestId = request.Id,
        Request = request,
        ListingId = request.ListingId,
        OwnerId = request.Listing.OwnerId,
        BorrowerId = request.BorrowerId,
        StartDate = request.StartDate,
        EndDate = request.EndDate,
        CreatedAt = now,
        UpdatedAt = now
    };

    public bool ConfirmOwnerHandover(DateTimeOffset now)
    {
        if (Status != BorrowingTransactionStatus.Reserved || OwnerHandoverConfirmedAt is not null) return false;
        OwnerHandoverConfirmedAt = now;
        UpdatedAt = now;
        return true;
    }

    public bool ConfirmBorrowerReceipt(DateTimeOffset now)
    {
        if (Status != BorrowingTransactionStatus.Reserved || OwnerHandoverConfirmedAt is null ||
            BorrowerReceiptConfirmedAt is not null) return false;
        BorrowerReceiptConfirmedAt = now;
        Status = BorrowingTransactionStatus.Active;
        UpdatedAt = now;
        return true;
    }

    public bool RequestReturn(DateTimeOffset now)
    {
        if (Status != BorrowingTransactionStatus.Active) return false;
        ReturnRequestedAt = now;
        Status = BorrowingTransactionStatus.ReturnPending;
        UpdatedAt = now;
        return true;
    }

    public bool ConfirmReturn(DateTimeOffset now)
    {
        if (Status != BorrowingTransactionStatus.ReturnPending) return false;
        ReturnedAt = now;
        Status = BorrowingTransactionStatus.Completed;
        UpdatedAt = now;
        return true;
    }

    public bool ReportReturnCondition(ItemCondition condition, string? note, DateTimeOffset now)
    {
        if (Status != BorrowingTransactionStatus.Completed || ReturnConditionReportedAt is not null ||
            !Enum.IsDefined(condition)) return false;
        ReturnCondition = condition;
        ReturnConditionNote = note;
        ReturnConditionReportedAt = now;
        UpdatedAt = now;
        return true;
    }

    public bool ReportBorrowerReturnCondition(ItemCondition condition, string? note, DateTimeOffset now)
    {
        if (Status != BorrowingTransactionStatus.Completed || BorrowerReturnConditionReportedAt is not null ||
            !Enum.IsDefined(condition)) return false;
        BorrowerReturnCondition = condition;
        BorrowerReturnConditionNote = note;
        BorrowerReturnConditionReportedAt = now;
        UpdatedAt = now;
        return true;
    }

    public bool Cancel(DateTimeOffset now)
    {
        if (Status != BorrowingTransactionStatus.Reserved) return false;
        Status = BorrowingTransactionStatus.Cancelled;
        UpdatedAt = now;
        return true;
    }
}
