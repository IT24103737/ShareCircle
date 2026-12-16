using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShareCircle.Domain.Entities;
using ShareCircle.Infrastructure.Identity;

namespace ShareCircle.Infrastructure.Persistence.Configurations;

public class VerificationChallengeConfiguration
    : IEntityTypeConfiguration<VerificationChallenge>
{
    public void Configure(
        EntityTypeBuilder<VerificationChallenge> builder)
    {
        builder.ToTable("VerificationChallenges");

        builder.HasKey(challenge => challenge.Id);

        builder.Property(challenge => challenge.Purpose)
            .IsRequired();

        builder.Property(challenge => challenge.Destination)
            .IsRequired()
            .HasMaxLength(256);

        builder.Property(challenge => challenge.CodeHash)
            .IsRequired()
            .HasMaxLength(128);

        builder.Property(challenge => challenge.CreatedAt)
            .IsRequired();

        builder.Property(challenge => challenge.ExpiresAt)
            .IsRequired();

        builder.Property(challenge => challenge.FailedAttempts)
            .HasDefaultValue(0);

        builder.Property(challenge => challenge.ConcurrencyToken)
            .IsConcurrencyToken();

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(challenge => challenge.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(challenge => new
        {
            challenge.UserId,
            challenge.Purpose,
            challenge.CreatedAt
        });

        builder.HasIndex(challenge => challenge.ExpiresAt);

        builder.HasIndex(challenge => new
        {
            challenge.UserId,
            challenge.Purpose
        })
        .IsUnique()
        .HasFilter(
            "\"ConsumedAt\" IS NULL AND \"InvalidatedAt\" IS NULL");
    }
}