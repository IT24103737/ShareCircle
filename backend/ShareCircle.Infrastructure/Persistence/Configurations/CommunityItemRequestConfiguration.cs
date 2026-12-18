using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShareCircle.Domain.Entities;
using ShareCircle.Infrastructure.Identity;

namespace ShareCircle.Infrastructure.Persistence.Configurations;

public sealed class CommunityItemRequestConfiguration : IEntityTypeConfiguration<CommunityItemRequest>
{
    public void Configure(EntityTypeBuilder<CommunityItemRequest> builder)
    {
        builder.ToTable("CommunityItemRequests");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Title).HasMaxLength(120).IsRequired();
        builder.Property(item => item.Description).HasMaxLength(1000).IsRequired();
        builder.Property(item => item.City).HasMaxLength(100).IsRequired();
        builder.Property<uint>("Version").IsRowVersion();
        builder.HasIndex(item => new { item.IsClosed, item.CreatedAt, item.Id });
        builder.HasIndex(item => new { item.RequesterId, item.CreatedAt, item.Id });
        builder.HasOne(item => item.Category).WithMany().HasForeignKey(item => item.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(item => item.RequesterId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
