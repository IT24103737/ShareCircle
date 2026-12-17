using ShareCircle.Domain.Enums;

namespace ShareCircle.Domain.Entities;

public sealed class ExchangeRequest
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid RequestedListingId { get; init; }
    public ItemListing RequestedListing { get; set; } = null!;
    public Guid OfferedListingId { get; init; }
    public ItemListing OfferedListing { get; set; } = null!;
    public Guid RequesterId { get; init; }
    public ExchangeRequestStatus Status { get; private set; } = ExchangeRequestStatus.Pending;
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public DateTimeOffset? RequesterConfirmedAt { get; private set; }
    public DateTimeOffset? OwnerConfirmedAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }

    public static ExchangeRequest Create(ItemListing requested, ItemListing offered, Guid requesterId,
        DateTimeOffset now) => new()
    {
        RequestedListingId = requested.Id,
        RequestedListing = requested,
        OfferedListingId = offered.Id,
        OfferedListing = offered,
        RequesterId = requesterId,
        CreatedAt = now,
        UpdatedAt = now
    };

    public bool Approve(DateTimeOffset now)
    {
        if (Status != ExchangeRequestStatus.Pending) return false;
        Status = ExchangeRequestStatus.Approved;
        UpdatedAt = now;
        return true;
    }

    public bool Decline(DateTimeOffset now)
    {
        if (Status != ExchangeRequestStatus.Pending) return false;
        Status = ExchangeRequestStatus.Declined;
        UpdatedAt = now;
        return true;
    }

    public bool Cancel(DateTimeOffset now)
    {
        if (Status == ExchangeRequestStatus.Pending ||
            (Status == ExchangeRequestStatus.Approved && RequesterConfirmedAt is null && OwnerConfirmedAt is null))
        {
            Status = ExchangeRequestStatus.Cancelled;
            UpdatedAt = now;
            return true;
        }
        return false;
    }

    public bool Confirm(Guid actorId, DateTimeOffset now)
    {
        if (Status != ExchangeRequestStatus.Approved) return false;
        if (actorId == RequesterId)
        {
            if (RequesterConfirmedAt is not null) return false;
            RequesterConfirmedAt = now;
        }
        else if (actorId == RequestedListing.OwnerId)
        {
            if (OwnerConfirmedAt is not null) return false;
            OwnerConfirmedAt = now;
        }
        else return false;

        UpdatedAt = now;
        if (RequesterConfirmedAt is not null && OwnerConfirmedAt is not null)
        {
            Status = ExchangeRequestStatus.Completed;
            CompletedAt = now;
        }
        return true;
    }
}
