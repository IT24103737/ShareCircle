namespace ShareCircle.Application.DTOs.Borrowing;

public sealed class CreateBorrowRequest
{
    public Guid ListingId { get; init; }
    public DateOnly StartDate { get; init; }
    public DateOnly EndDate { get; init; }
}
