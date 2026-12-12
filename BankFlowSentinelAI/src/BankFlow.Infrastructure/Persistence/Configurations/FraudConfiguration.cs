using System.Text.Json;
using BankFlow.Domain.Ai;
using BankFlow.Domain.Fraud;
using BankFlow.Domain.Payments;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BankFlow.Infrastructure.Persistence.Configurations;

public class FraudAlertConfiguration : IEntityTypeConfiguration<FraudAlert>
{
    public void Configure(EntityTypeBuilder<FraudAlert> builder)
    {
        builder.ToTable("FraudAlerts");

        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).ValueGeneratedNever();

        builder.HasOne<Payment>().WithOne().HasForeignKey<FraudAlert>(a => a.PaymentId).OnDelete(DeleteBehavior.Restrict);

        // Signals are a snapshot of why the payment was held. They are read whole and never queried.
        builder.Ignore(a => a.Signals);
        builder.Property<List<FraudSignal>>("_signals")
            .HasColumnName("Signals")
            .HasConversion(
                signals => JsonSerializer.Serialize(signals, JsonSerializerOptions.Default),
                json => JsonSerializer.Deserialize<List<FraudSignal>>(json, JsonSerializerOptions.Default) ?? new(),
                new ValueComparer<List<FraudSignal>>(
                    (a, b) => a!.SequenceEqual(b!),
                    signals => signals.Aggregate(0, (hash, s) => HashCode.Combine(hash, s)),
                    signals => signals.ToList()));

        builder.Property(a => a.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(a => a.ReviewedBy).HasMaxLength(320);
        builder.Property(a => a.ReviewNote).HasMaxLength(500);
        builder.Property<byte[]>("RowVersion").IsRowVersion();

        builder.HasIndex(a => new { a.Status, a.CreatedAtUtc });
    }
}

public class AlertAnalysisConfiguration : IEntityTypeConfiguration<AlertAnalysis>
{
    public void Configure(EntityTypeBuilder<AlertAnalysis> builder)
    {
        builder.ToTable("AlertAnalyses");

        builder.HasKey(a => a.AlertId);
        builder.Property(a => a.AlertId).ValueGeneratedNever();
        builder.HasOne<FraudAlert>().WithOne().HasForeignKey<AlertAnalysis>(a => a.AlertId).OnDelete(DeleteBehavior.Restrict);

        builder.Property(a => a.Summary).HasMaxLength(1000);
        builder.Property(a => a.Suggestion).HasConversion<string>().HasMaxLength(20);
        builder.Property(a => a.Model).HasMaxLength(100);
    }
}
