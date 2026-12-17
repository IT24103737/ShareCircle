using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShareCircle.Domain.Entities;
using ShareCircle.Infrastructure.Identity;

namespace ShareCircle.Infrastructure.Persistence.Configurations;

public sealed class MessageThreadConfiguration : IEntityTypeConfiguration<MessageThread>
{
    public void Configure(EntityTypeBuilder<MessageThread> builder)
    {
        builder.ToTable("MessageThreads", table => table.HasCheckConstraint(
            "CK_MessageThreads_Participants", "\"OwnerId\" <> \"ParticipantId\""));
        builder.HasKey(thread => thread.Id);
        builder.Property<uint>("Version").IsRowVersion();
        builder.HasIndex(thread => new { thread.ListingId, thread.ParticipantId }).IsUnique();
        builder.HasIndex(thread => new { thread.OwnerId, thread.UpdatedAt });
        builder.HasIndex(thread => new { thread.ParticipantId, thread.UpdatedAt });
        builder.HasOne(thread => thread.Listing).WithMany().HasForeignKey(thread => thread.ListingId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(thread => thread.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(thread => thread.ParticipantId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
