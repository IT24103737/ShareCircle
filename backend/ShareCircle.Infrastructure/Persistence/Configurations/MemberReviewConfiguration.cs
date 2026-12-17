using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShareCircle.Domain.Entities;
using ShareCircle.Infrastructure.Identity;

namespace ShareCircle.Infrastructure.Persistence.Configurations;

public sealed class MemberReviewConfiguration : IEntityTypeConfiguration<MemberReview>
{
    public void Configure(EntityTypeBuilder<MemberReview> builder)
    {
        builder.ToTable("MemberReviews", table =>
        {
            table.HasCheckConstraint("CK_MemberReviews_Rating", "\"Rating\" BETWEEN 1 AND 5");
            table.HasCheckConstraint("CK_MemberReviews_TransactionType", "\"TransactionType\" IN ('Borrowing', 'Donation', 'Exchange')");
            table.HasCheckConstraint("CK_MemberReviews_DifferentMembers", "\"ReviewerId\" <> \"ReviewedUserId\"");
        });
        builder.HasKey(review => review.Id);
        builder.Property(review => review.TransactionType).HasMaxLength(16);
        builder.Property(review => review.Comment).HasMaxLength(500);
        builder.HasIndex(review => new { review.TransactionType, review.TransactionId, review.ReviewerId }).IsUnique();
        builder.HasIndex(review => new { review.ReviewedUserId, review.CreatedAt, review.Id });
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(review => review.ReviewerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(review => review.ReviewedUserId).OnDelete(DeleteBehavior.Restrict);
    }
}
