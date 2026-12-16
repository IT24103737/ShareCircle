using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShareCircle.Domain.Entities;
using ShareCircle.Infrastructure.Identity;

namespace ShareCircle.Infrastructure.Persistence.Configurations;

public sealed class ItemListingConfiguration : IEntityTypeConfiguration<ItemListing>
{
    public void Configure(EntityTypeBuilder<ItemListing> builder)
    {
        builder.ToTable("ItemListings", table =>
        {
            table.HasCheckConstraint("CK_ItemListings_Condition", "\"Condition\" IN ('New', 'LikeNew', 'Good', 'Fair', 'Poor')");
            table.HasCheckConstraint("CK_ItemListings_ListingType", "\"ListingType\" IN ('Borrow', 'Donate', 'Exchange')");
            table.HasCheckConstraint("CK_ItemListings_Status", "\"Status\" IN ('Available', 'Unavailable', 'Archived')");
        });
        builder.HasKey(listing => listing.Id);
        builder.Property(listing => listing.Title).HasMaxLength(120).IsRequired();
        builder.Property(listing => listing.Description).HasMaxLength(2000).IsRequired();
        builder.Property(listing => listing.City).HasMaxLength(100).IsRequired();
        builder.Property(listing => listing.Condition).HasConversion<string>().HasMaxLength(16);
        builder.Property(listing => listing.ListingType).HasConversion<string>().HasMaxLength(16);
        builder.Property(listing => listing.Status).HasConversion<string>().HasMaxLength(16);
        builder.Property<uint>("Version").IsRowVersion();

        builder.HasIndex(listing => new { listing.CreatedAt, listing.Id });
        builder.HasIndex(listing => new { listing.OwnerId, listing.CreatedAt, listing.Id });
        builder.HasIndex(listing => new { listing.CategoryId, listing.Status });

        builder.HasOne(listing => listing.Category)
            .WithMany()
            .HasForeignKey(listing => listing.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(listing => listing.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
