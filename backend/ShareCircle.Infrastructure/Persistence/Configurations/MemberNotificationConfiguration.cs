using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShareCircle.Domain.Entities;
using ShareCircle.Infrastructure.Identity;

namespace ShareCircle.Infrastructure.Persistence.Configurations;

public sealed class MemberNotificationConfiguration : IEntityTypeConfiguration<MemberNotification>
{
    public void Configure(EntityTypeBuilder<MemberNotification> builder)
    {
        builder.ToTable("MemberNotifications", table => table.HasCheckConstraint(
            "CK_MemberNotifications_Category", "\"Category\" IN ('Borrowing', 'Donations', 'Exchanges', 'Messages')"));
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Category).HasConversion<string>().HasMaxLength(16);
        builder.Property(item => item.Message).HasMaxLength(500).IsRequired();
        builder.Property(item => item.TargetPath).HasMaxLength(32).IsRequired();
        builder.HasIndex(item => new { item.RecipientId, item.CreatedAt, item.Id });
        builder.HasIndex(item => new { item.RecipientId, item.Category }).HasFilter("\"ReadAt\" IS NULL");
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(item => item.RecipientId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(item => item.ActorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
