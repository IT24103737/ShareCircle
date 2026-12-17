using System.Text.Json.Serialization;
using ShareCircle.Domain.Enums;

namespace ShareCircle.Application.DTOs.Exchanges;

public sealed record ExchangeRequestResponse(
    Guid Id,
    Guid RequestedListingId,
    string RequestedListingTitle,
    Guid RequestedOwnerId,
    Guid OfferedListingId,
    string OfferedListingTitle,
    Guid RequesterId,
    [property: JsonConverter(typeof(JsonStringEnumConverter<ExchangeRequestStatus>))]
    ExchangeRequestStatus Status,
    bool RequesterConfirmed,
    bool OwnerConfirmed,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record ExchangeRequestPage(
    IReadOnlyList<ExchangeRequestResponse> Items,
    int Page,
    int PageSize,
    int TotalCount);

public sealed record CreateExchangeRequest(Guid RequestedListingId, Guid OfferedListingId);

public enum ExchangeWriteStatus { Saved, Invalid, NotFound, Conflict }

public sealed record ExchangeWriteResult(ExchangeWriteStatus Status, ExchangeRequestResponse? Request = null);
