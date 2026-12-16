using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShareCircle.Domain.Entities;

namespace ShareCircle.Infrastructure.Persistence.Configurations;

public sealed class ListingPhotoConfiguration : IEntityTypeConfiguration<ListingPhoto>
{
    public void Configure(EntityTypeBuilder<ListingPhoto> builder)
    {
        builder.ToTable("ListingPhotos");
        builder.HasKey(photo => photo.ListingId);
        builder.Property(photo => photo.Content).IsRequired();
        builder.HasOne<ItemListing>().WithOne(listing => listing.Photo)
            .HasForeignKey<ListingPhoto>(photo => photo.ListingId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
