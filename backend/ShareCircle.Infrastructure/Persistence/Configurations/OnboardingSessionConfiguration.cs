using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShareCircle.Domain.Entities;
using ShareCircle.Infrastructure.Identity;

namespace ShareCircle.Infrastructure.Persistence.Configurations;

public class OnboardingSessionConfiguration
    : IEntityTypeConfiguration<OnboardingSession>
{
    public void Configure(
        EntityTypeBuilder<OnboardingSession> builder)
    {
        builder.ToTable("OnboardingSessions");

        builder.HasKey(session => session.Id);

        builder.Property(session => session.TokenHash)
            .IsRequired()
            .HasMaxLength(64);

        builder.Property(session => session.CreatedAt)
            .IsRequired();

        builder.Property(session => session.ExpiresAt)
            .IsRequired();

        builder.Property(session => session.ConcurrencyToken)
            .IsConcurrencyToken();

        builder.HasIndex(session => session.TokenHash)
            .IsUnique();

        builder.HasIndex(session => session.UserId);

        builder.HasIndex(session => session.ExpiresAt);

        builder.HasIndex(session => session.UserId)
            .IsUnique()
            .HasFilter("\"RevokedAt\" IS NULL");

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(session => session.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
