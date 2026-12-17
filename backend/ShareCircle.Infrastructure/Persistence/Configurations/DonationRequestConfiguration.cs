using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShareCircle.Domain.Entities;
using ShareCircle.Infrastructure.Identity;

namespace ShareCircle.Infrastructure.Persistence.Configurations;

public sealed class DonationRequestConfiguration : IEntityTypeConfiguration<DonationRequest>
{
    public void Configure(EntityTypeBuilder<DonationRequest> builder)
    {
        builder.ToTable("DonationRequests", table =>
        {
            table.HasCheckConstraint("CK_DonationRequests_Status",
                "\"Status\" IN ('Pending', 'Approved', 'Declined', 'Cancelled', 'Completed')");
        });
        builder.HasKey(request => request.Id);
        builder.Property(request => request.Status).HasConversion<string>().HasMaxLength(16);
        builder.Property<uint>("Version").IsRowVersion();
        builder.HasIndex(request => new { request.ListingId, request.Status });
        builder.HasIndex(request => new { request.RecipientId, request.CreatedAt, request.Id });
        builder.HasIndex(request => request.ListingId).IsUnique().HasFilter("\"Status\" = 'Approved'");
        builder.HasIndex(request => new { request.RecipientId, request.ListingId }).IsUnique()
            .HasFilter("\"Status\" IN ('Pending', 'Approved')");
        builder.HasOne(request => request.Listing).WithMany().HasForeignKey(request => request.ListingId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(request => request.RecipientId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
