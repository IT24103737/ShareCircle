using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShareCircle.Domain.Entities;
using ShareCircle.Infrastructure.Identity;

namespace ShareCircle.Infrastructure.Persistence.Configurations;

public sealed class BorrowRequestConfiguration : IEntityTypeConfiguration<BorrowRequest>
{
    public void Configure(EntityTypeBuilder<BorrowRequest> builder)
    {
        builder.ToTable("BorrowRequests", table =>
        {
            table.HasCheckConstraint("CK_BorrowRequests_DateRange", "\"EndDate\" > \"StartDate\"");
            table.HasCheckConstraint("CK_BorrowRequests_Status",
                "\"Status\" IN ('Pending', 'Approved', 'Declined', 'Cancelled', 'Completed')");
        });
        builder.HasKey(request => request.Id);
        builder.Property(request => request.Status).HasConversion<string>().HasMaxLength(16);
        builder.Property<uint>("Version").IsRowVersion();
        builder.HasIndex(request => new { request.BorrowerId, request.CreatedAt, request.Id });
        builder.HasIndex(request => new { request.ListingId, request.Status, request.StartDate, request.EndDate });
        builder.HasIndex(request => new { request.BorrowerId, request.ListingId, request.StartDate, request.EndDate })
            .IsUnique().HasFilter("\"Status\" IN ('Pending', 'Approved')");

        builder.HasOne(request => request.Listing).WithMany().HasForeignKey(request => request.ListingId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(request => request.BorrowerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
