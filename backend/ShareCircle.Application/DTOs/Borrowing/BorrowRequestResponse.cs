using System.Text.Json.Serialization;
using ShareCircle.Domain.Enums;

namespace ShareCircle.Application.DTOs.Borrowing;

public sealed record BorrowRequestResponse(
    Guid Id,
    Guid ListingId,
    string ListingTitle,
    Guid OwnerId,
    Guid BorrowerId,
    DateOnly StartDate,
    DateOnly EndDate,
    [property: JsonConverter(typeof(JsonStringEnumConverter<BorrowRequestStatus>))]
    BorrowRequestStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    [property: JsonConverter(typeof(JsonStringEnumConverter<BorrowingTransactionStatus>))]
    BorrowingTransactionStatus? TransactionStatus,
    bool OwnerHandoverConfirmed,
    bool BorrowerReceiptConfirmed)
{
    public bool ReturnConditionReported { get; init; }
    public bool BorrowerReturnConditionReported { get; init; }
}

public sealed record BorrowRequestPage(
    IReadOnlyList<BorrowRequestResponse> Items,
    int Page,
    int PageSize,
    int TotalCount);
