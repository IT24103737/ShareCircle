using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShareCircle.Domain.Entities;
using ShareCircle.Infrastructure.Identity;

namespace ShareCircle.Infrastructure.Persistence.Configurations;

public sealed class CommunityOfferConfiguration : IEntityTypeConfiguration<CommunityOffer>
{
    public void Configure(EntityTypeBuilder<CommunityOffer> builder)
    {
        builder.ToTable("CommunityOffers");
        builder.HasKey(item => item.Id);
        builder.Property<uint>("Version").IsRowVersion();
        builder.HasIndex(item => item.ListingId).IsUnique().HasFilter("\"WithdrawnAt\" IS NULL");
        builder.HasIndex(item => new { item.OffererId, item.CreatedAt });
        builder.HasIndex(item => new { item.RequestId, item.CreatedAt });
        builder.HasOne(item => item.Request).WithMany().HasForeignKey(item => item.RequestId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Listing).WithMany().HasForeignKey(item => item.ListingId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(item => item.OffererId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<MessageThread>().WithMany().HasForeignKey(item => item.ThreadId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
