namespace ShareCircle.Domain.Enums;

public enum BorrowingTransactionStatus
{
    Reserved = 1,
    Active = 2,
    ReturnPending = 3,
    Completed = 4,
    Cancelled = 5
}
