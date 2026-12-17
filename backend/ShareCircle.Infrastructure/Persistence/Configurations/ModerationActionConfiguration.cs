using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShareCircle.Domain.Entities;

namespace ShareCircle.Infrastructure.Persistence.Configurations;

public sealed class ModerationActionConfiguration : IEntityTypeConfiguration<ModerationAction>
{
    public void Configure(EntityTypeBuilder<ModerationAction> builder)
    {
        builder.HasKey(action => action.Id);
        builder.Property(action => action.TargetType).HasMaxLength(16);
        builder.Property(action => action.Action).HasMaxLength(16);
        builder.Property(action => action.Reason).HasMaxLength(500);
        builder.HasIndex(action => new { action.TargetId, action.CreatedAt });
    }
}
