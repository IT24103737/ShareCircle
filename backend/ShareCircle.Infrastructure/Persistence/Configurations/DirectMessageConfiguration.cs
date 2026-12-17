using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShareCircle.Domain.Entities;
using ShareCircle.Infrastructure.Identity;

namespace ShareCircle.Infrastructure.Persistence.Configurations;

public sealed class DirectMessageConfiguration : IEntityTypeConfiguration<DirectMessage>
{
    public void Configure(EntityTypeBuilder<DirectMessage> builder)
    {
        builder.ToTable("DirectMessages");
        builder.HasKey(message => message.Id);
        builder.Property(message => message.Body).HasMaxLength(1000).IsRequired();
        builder.HasIndex(message => new { message.ThreadId, message.CreatedAt, message.Id });
        builder.HasIndex(message => new { message.SenderId, message.CreatedAt });
        builder.HasOne(message => message.Thread).WithMany().HasForeignKey(message => message.ThreadId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(message => message.SenderId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
