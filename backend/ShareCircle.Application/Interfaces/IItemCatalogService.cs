using ShareCircle.Application.DTOs.Items;

namespace ShareCircle.Application.Interfaces;

public interface IItemCatalogService
{
    Task<IReadOnlyList<CategoryResponse>> GetCategoriesAsync(CancellationToken cancellationToken);

    Task<ListingPage> DiscoverAsync(ListingQuery query, CancellationToken cancellationToken);

    Task<ListingResponse?> GetPublicListingAsync(Guid id, CancellationToken cancellationToken);

    Task<ListingHistory?> GetPublicHistoryAsync(Guid id, CancellationToken cancellationToken);

    Task<ListingPage> GetOwnerListingsAsync(Guid ownerId, ListingPageQuery query, CancellationToken cancellationToken);

    Task<ListingWriteResult> CreateAsync(Guid ownerId, ListingRequest request, CancellationToken cancellationToken);

    Task<ListingWriteResult> UpdateAsync(Guid ownerId, Guid id, ListingRequest request, CancellationToken cancellationToken);

    Task<ListingWriteStatus> ArchiveAsync(Guid ownerId, Guid id, CancellationToken cancellationToken);
    Task<ListingWriteStatus> RestoreAsync(Guid ownerId, Guid id, CancellationToken cancellationToken);

    Task<ListingPage> GetWishlistAsync(Guid userId, ListingPageQuery query, CancellationToken cancellationToken);

    Task<bool> IsWishlistedAsync(Guid userId, Guid listingId, CancellationToken cancellationToken);

    Task<ListingWriteStatus> AddToWishlistAsync(Guid userId, Guid listingId, CancellationToken cancellationToken);

    Task RemoveFromWishlistAsync(Guid userId, Guid listingId, CancellationToken cancellationToken);

    Task<byte[]?> GetPublicPhotoAsync(Guid listingId, CancellationToken cancellationToken);

    Task<ListingWriteStatus> SavePhotoAsync(Guid ownerId, Guid listingId, byte[] input, CancellationToken cancellationToken);

    Task<ListingWriteStatus> RemovePhotoAsync(Guid ownerId, Guid listingId, CancellationToken cancellationToken);
}
