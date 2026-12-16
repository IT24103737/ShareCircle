using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShareCircle.Domain.Entities;
using ShareCircle.Infrastructure.Identity;

namespace ShareCircle.Infrastructure.Persistence.Configurations;

public sealed class WishlistEntryConfiguration : IEntityTypeConfiguration<WishlistEntry>
{
    public void Configure(EntityTypeBuilder<WishlistEntry> builder)
    {
        builder.ToTable("WishlistEntries");
        builder.HasKey(entry => new { entry.UserId, entry.ListingId });
        builder.HasIndex(entry => new { entry.ListingId, entry.UserId });
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(entry => entry.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ItemListing>().WithMany().HasForeignKey(entry => entry.ListingId).OnDelete(DeleteBehavior.Cascade);
    }
}
