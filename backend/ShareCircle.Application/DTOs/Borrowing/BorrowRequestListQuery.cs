using System.ComponentModel.DataAnnotations;
using ShareCircle.Application.DTOs.Items;

namespace ShareCircle.Application.DTOs.Borrowing;

public enum BorrowRequestGroup
{
    All,
    Ongoing,
    Completed,
    Closed
}

public sealed class BorrowRequestListQuery : ListingPageQuery
{
    [EnumDataType(typeof(BorrowRequestGroup))]
    public BorrowRequestGroup Group { get; init; } = BorrowRequestGroup.All;
}
