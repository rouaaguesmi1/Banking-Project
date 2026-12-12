using BankFlow.Domain.Accounts;
using BankFlow.Domain.Customers;
using BankFlow.Domain.Payments;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BankFlow.Infrastructure.Persistence.Configurations;

public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("Payments", table =>
        {
            table.HasCheckConstraint("CK_Payments_AmountPositive", "[Amount] > 0");
            table.HasCheckConstraint("CK_Payments_DifferentAccounts", "[SourceAccountId] <> [DestinationAccountId]");
        });

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();

        builder.HasOne<Customer>().WithMany().HasForeignKey(p => p.InitiatedBy).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Account>().WithMany().HasForeignKey(p => p.SourceAccountId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Account>().WithMany().HasForeignKey(p => p.DestinationAccountId).OnDelete(DeleteBehavior.Restrict);

        builder.ComplexProperty(p => p.Amount, money => money.ConfigureMoney(""));

        builder.Property(p => p.SourceAccountNumber).HasMaxLength(20);
        builder.Property(p => p.DestinationAccountNumber).HasMaxLength(20);
        builder.Property(p => p.Reference).HasMaxLength(Payment.MaxReferenceLength);
        builder.Property(p => p.IdempotencyKey).HasMaxLength(64);
        builder.Property(p => p.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(p => p.StatusReason).HasMaxLength(500);
        builder.Property<byte[]>("RowVersion").IsRowVersion();

        // The database, not the application, is what finally stops a retry from paying twice.
        builder.HasIndex(p => new { p.InitiatedBy, p.IdempotencyKey }).IsUnique();
        builder.HasIndex(p => new { p.InitiatedBy, p.CreatedAtUtc });
    }
}
