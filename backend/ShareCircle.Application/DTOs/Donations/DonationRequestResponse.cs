using System.Text.Json.Serialization;
using ShareCircle.Domain.Enums;

namespace ShareCircle.Application.DTOs.Donations;

public sealed record DonationRequestResponse(
    Guid Id,
    Guid ListingId,
    string ListingTitle,
    Guid OwnerId,
    Guid RecipientId,
    [property: JsonConverter(typeof(JsonStringEnumConverter<DonationRequestStatus>))]
    DonationRequestStatus Status,
    bool OwnerHandoverConfirmed,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record DonationRequestPage(
    IReadOnlyList<DonationRequestResponse> Items,
    int Page,
    int PageSize,
    int TotalCount);

public enum DonationWriteStatus { Saved, Invalid, NotFound, Conflict }

public sealed record DonationWriteResult(DonationWriteStatus Status, DonationRequestResponse? Request = null);
