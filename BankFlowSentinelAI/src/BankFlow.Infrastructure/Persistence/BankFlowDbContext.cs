using BankFlow.Domain.Accounts;
using BankFlow.Domain.Ai;
using BankFlow.Domain.Audit;
using BankFlow.Domain.Customers;
using BankFlow.Domain.Fraud;
using BankFlow.Domain.Identity;
using BankFlow.Domain.Payments;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace BankFlow.Infrastructure.Persistence;

public class BankFlowDbContext : DbContext
{
    public BankFlowDbContext(DbContextOptions<BankFlowDbContext> options) : base(options) { }

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<LedgerEntry> LedgerEntries => Set<LedgerEntry>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<FraudAlert> FraudAlerts => Set<FraudAlert>();
    public DbSet<AlertAnalysis> AlertAnalyses => Set<AlertAnalysis>();
    public DbSet<User> Users => Set<User>();
    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BankFlowDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // SQL Server's datetime2 forgets the time zone. Without this, clients receive timestamps with
        // no "Z" and read them as local time.
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();

        configurationBuilder.Properties<CustomerId>().HaveConversion<CustomerIdConverter>();
        configurationBuilder.Properties<AccountId>().HaveConversion<AccountIdConverter>();
        configurationBuilder.Properties<LedgerEntryId>().HaveConversion<LedgerEntryIdConverter>();
        configurationBuilder.Properties<PaymentId>().HaveConversion<PaymentIdConverter>();
        configurationBuilder.Properties<FraudAlertId>().HaveConversion<FraudAlertIdConverter>();
        configurationBuilder.Properties<UserId>().HaveConversion<UserIdConverter>();
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        EnsureHistoryIsAppendOnly();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        EnsureHistoryIsAppendOnly();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    private void EnsureHistoryIsAppendOnly()
    {
        var rewritten = ChangeTracker.Entries().Any(e =>
            e.Entity is (AuditEntry or LedgerEntry) && e.State is (EntityState.Modified or EntityState.Deleted));
        if (rewritten)
            throw new InvalidOperationException("Audit and ledger entries can only be added, never changed or deleted.");
    }

    private sealed class UtcDateTimeConverter()
        : ValueConverter<DateTime, DateTime>(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
    private sealed class CustomerIdConverter() : ValueConverter<CustomerId, Guid>(id => id.Value, v => new CustomerId(v));
    private sealed class AccountIdConverter() : ValueConverter<AccountId, Guid>(id => id.Value, v => new AccountId(v));
    private sealed class LedgerEntryIdConverter() : ValueConverter<LedgerEntryId, Guid>(id => id.Value, v => new LedgerEntryId(v));
    private sealed class PaymentIdConverter() : ValueConverter<PaymentId, Guid>(id => id.Value, v => new PaymentId(v));
    private sealed class FraudAlertIdConverter() : ValueConverter<FraudAlertId, Guid>(id => id.Value, v => new FraudAlertId(v));
    private sealed class UserIdConverter() : ValueConverter<UserId, Guid>(id => id.Value, v => new UserId(v));
}
