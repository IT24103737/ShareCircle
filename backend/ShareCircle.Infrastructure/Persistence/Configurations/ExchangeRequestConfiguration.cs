using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShareCircle.Domain.Entities;
using ShareCircle.Infrastructure.Identity;

namespace ShareCircle.Infrastructure.Persistence.Configurations;

public sealed class ExchangeRequestConfiguration : IEntityTypeConfiguration<ExchangeRequest>
{
    public void Configure(EntityTypeBuilder<ExchangeRequest> builder)
    {
        builder.ToTable("ExchangeRequests", table =>
        {
            table.HasCheckConstraint("CK_ExchangeRequests_DifferentListings",
                "\"RequestedListingId\" <> \"OfferedListingId\"");
            table.HasCheckConstraint("CK_ExchangeRequests_Status",
                "\"Status\" IN ('Pending', 'Approved', 'Declined', 'Cancelled', 'Completed')");
        });
        builder.HasKey(request => request.Id);
        builder.Property(request => request.Status).HasConversion<string>().HasMaxLength(16);
        builder.Property<uint>("Version").IsRowVersion();
        builder.HasIndex(request => new { request.RequesterId, request.CreatedAt, request.Id });
        builder.HasIndex(request => new { request.RequestedListingId, request.Status });
        builder.HasIndex(request => new { request.OfferedListingId, request.Status });
        builder.HasIndex(request => new { request.RequesterId, request.RequestedListingId, request.OfferedListingId })
            .IsUnique().HasFilter("\"Status\" IN ('Pending', 'Approved')");
        builder.HasOne(request => request.RequestedListing).WithMany()
            .HasForeignKey(request => request.RequestedListingId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(request => request.OfferedListing).WithMany()
            .HasForeignKey(request => request.OfferedListingId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(request => request.RequesterId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
