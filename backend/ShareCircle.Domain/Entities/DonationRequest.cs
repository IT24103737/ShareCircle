using ShareCircle.Domain.Enums;

namespace ShareCircle.Domain.Entities;

public sealed class DonationRequest
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid ListingId { get; init; }
    public ItemListing Listing { get; set; } = null!;
    public Guid RecipientId { get; init; }
    public DonationRequestStatus Status { get; private set; } = DonationRequestStatus.Pending;
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public DateTimeOffset? OwnerHandoverConfirmedAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }

    public static DonationRequest Create(ItemListing listing, Guid recipientId, DateTimeOffset now) => new()
    {
        ListingId = listing.Id,
        Listing = listing,
        RecipientId = recipientId,
        CreatedAt = now,
        UpdatedAt = now
    };

    public bool Approve(DateTimeOffset now)
    {
        if (Status != DonationRequestStatus.Pending) return false;
        Status = DonationRequestStatus.Approved;
        UpdatedAt = now;
        return true;
    }

    public bool Decline(DateTimeOffset now)
    {
        if (Status != DonationRequestStatus.Pending) return false;
        Status = DonationRequestStatus.Declined;
        UpdatedAt = now;
        return true;
    }

    public bool Cancel(DateTimeOffset now)
    {
        if (Status is not (DonationRequestStatus.Pending or DonationRequestStatus.Approved)) return false;
        Status = DonationRequestStatus.Cancelled;
        UpdatedAt = now;
        return true;
    }

    public bool ConfirmHandover(DateTimeOffset now)
    {
        if (Status != DonationRequestStatus.Approved || OwnerHandoverConfirmedAt is not null) return false;
        OwnerHandoverConfirmedAt = now;
        UpdatedAt = now;
        return true;
    }

    public bool Complete(DateTimeOffset now)
    {
        if (Status != DonationRequestStatus.Approved || OwnerHandoverConfirmedAt is null) return false;
        Status = DonationRequestStatus.Completed;
        CompletedAt = now;
        UpdatedAt = now;
        return true;
    }
}
