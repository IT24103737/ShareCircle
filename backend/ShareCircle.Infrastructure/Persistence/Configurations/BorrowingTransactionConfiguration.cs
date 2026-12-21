using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShareCircle.Domain.Entities;

namespace ShareCircle.Infrastructure.Persistence.Configurations;

public sealed class BorrowingTransactionConfiguration : IEntityTypeConfiguration<BorrowingTransaction>
{
    public void Configure(EntityTypeBuilder<BorrowingTransaction> builder)
    {
        builder.ToTable("BorrowingTransactions", table =>
        {
            table.HasCheckConstraint("CK_BorrowingTransactions_DateRange", "\"EndDate\" > \"StartDate\"");
            table.HasCheckConstraint("CK_BorrowingTransactions_Status",
                "\"Status\" IN ('Reserved', 'Active', 'ReturnPending', 'Completed', 'Cancelled')");
        });
        builder.HasKey(transaction => transaction.Id);
        builder.Property(transaction => transaction.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(transaction => transaction.ReturnCondition).HasConversion<string>().HasMaxLength(16);
        builder.Property(transaction => transaction.ReturnConditionNote).HasMaxLength(500);
        builder.Property(transaction => transaction.BorrowerReturnCondition).HasConversion<string>().HasMaxLength(16);
        builder.Property(transaction => transaction.BorrowerReturnConditionNote).HasMaxLength(500);
        builder.Property<uint>("Version").IsRowVersion();
        builder.HasIndex(transaction => transaction.ListingId);
        builder.HasOne(transaction => transaction.Request).WithOne(request => request.Transaction)
            .HasForeignKey<BorrowingTransaction>(transaction => transaction.BorrowRequestId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
