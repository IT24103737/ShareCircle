using ShareCircle.Domain.Enums;

namespace ShareCircle.Domain.Entities;

public sealed class BorrowRequest
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid ListingId { get; init; }
    public ItemListing Listing { get; set; } = null!;
    public BorrowingTransaction? Transaction { get; set; }
    public Guid BorrowerId { get; init; }
    public DateOnly StartDate { get; init; }
    public DateOnly EndDate { get; init; }
    public BorrowRequestStatus Status { get; private set; } = BorrowRequestStatus.Pending;
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public static BorrowRequest Create(Guid listingId, Guid borrowerId, DateOnly startDate,
        DateOnly endDate, DateTimeOffset now) => new()
    {
        ListingId = listingId,
        BorrowerId = borrowerId,
        StartDate = startDate,
        EndDate = endDate,
        CreatedAt = now,
        UpdatedAt = now
    };

    public bool Approve(DateTimeOffset now)
    {
        if (Status != BorrowRequestStatus.Pending) return false;
        Status = BorrowRequestStatus.Approved;
        UpdatedAt = now;
        return true;
    }

    public bool Decline(DateTimeOffset now)
    {
        if (Status != BorrowRequestStatus.Pending) return false;
        Status = BorrowRequestStatus.Declined;
        UpdatedAt = now;
        return true;
    }

    public bool Cancel(DateTimeOffset now)
    {
        if (Status is not (BorrowRequestStatus.Pending or BorrowRequestStatus.Approved))
        {
            return false;
        }

        Status = BorrowRequestStatus.Cancelled;
        UpdatedAt = now;
        return true;
    }

    public bool Complete(DateTimeOffset now)
    {
        if (Status != BorrowRequestStatus.Approved ||
            Transaction?.Status != BorrowingTransactionStatus.Completed) return false;
        Status = BorrowRequestStatus.Completed;
        UpdatedAt = now;
        return true;
    }
}
