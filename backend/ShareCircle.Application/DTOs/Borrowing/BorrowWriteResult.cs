namespace ShareCircle.Application.DTOs.Borrowing;

public enum BorrowWriteStatus
{
    Saved,
    Invalid,
    NotFound,
    Conflict
}

public sealed record BorrowWriteResult(BorrowWriteStatus Status, BorrowRequestResponse? Request = null);
