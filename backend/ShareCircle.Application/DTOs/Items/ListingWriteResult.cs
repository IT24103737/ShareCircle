namespace ShareCircle.Application.DTOs.Items;

public enum ListingWriteStatus
{
    Saved,
    NotFound,
    InvalidCategory,
    InvalidPhoto,
    Conflict
}

public sealed record ListingWriteResult(ListingWriteStatus Status, ListingResponse? Listing = null);
