using BankFlow.Domain.Accounts;
using BankFlow.Domain.Payments;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BankFlow.Infrastructure.Persistence.Configurations;

public class LedgerEntryConfiguration : IEntityTypeConfiguration<LedgerEntry>
{
    public void Configure(EntityTypeBuilder<LedgerEntry> builder)
    {
        builder.ToTable("LedgerEntries", table =>
            table.HasCheckConstraint("CK_LedgerEntries_AmountPositive", "[Amount] > 0"));

        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();

        builder.HasOne<Account>().WithMany().HasForeignKey(e => e.AccountId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Payment>().WithMany().HasForeignKey(e => e.PaymentId).OnDelete(DeleteBehavior.Restrict);

        builder.ComplexProperty(e => e.Amount, money => money.ConfigureMoney(""));

        builder.Property(e => e.Direction).HasConversion<string>().HasMaxLength(10);
        builder.Property(e => e.BalanceAfter).HasPrecision(18, 2);
        builder.Property(e => e.Description).HasMaxLength(Payment.MaxReferenceLength);
        builder.Property(e => e.CounterpartyAccountNumber).HasMaxLength(20);

        builder.HasIndex(e => new { e.AccountId, e.OccurredAtUtc });
    }
}
