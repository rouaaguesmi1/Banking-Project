using BankFlow.Domain.Accounts;
using BankFlow.Domain.Fraud;
using BankFlow.Infrastructure.Identity;
using BankFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BankFlow.IntegrationTests.Persistence;

public class DemoDataSeederTests
{
    [Fact]
    public async Task SeededBalances_MatchTheLedger_AndSeedingTwiceChangesNothing()
    {
        var options = new DbContextOptionsBuilder<BankFlowDbContext>()
            .UseSqlServer(TestConnectionStringFactory.CreateUnique()).Options;
        await using var db = new BankFlowDbContext(options);
        try
        {
            await db.Database.MigrateAsync();
            var seeder = new DemoDataSeeder(db, new Pbkdf2PasswordHasher(), TimeProvider.System);
            await seeder.SeedAsync("bankflow-demo-1");
            var entryCount = await db.LedgerEntries.CountAsync();
            await seeder.SeedAsync("bankflow-demo-1");
            Assert.Equal(entryCount, await db.LedgerEntries.CountAsync());

            db.ChangeTracker.Clear();
            var entries = await db.LedgerEntries.ToListAsync();
            foreach (var account in await db.Accounts.ToListAsync())
            {
                var total = entries.Where(e => e.AccountId == account.Id)
                    .Sum(e => e.Direction == LedgerDirection.Credit ? e.Amount.Amount : -e.Amount.Amount);
                Assert.Equal(account.Balance.Amount, total);
            }

            var alerts = await db.FraudAlerts.ToListAsync();
            Assert.Equal(2, alerts.Count(a => a.Status == FraudAlertStatus.Open));
            Assert.All(alerts, a => Assert.True(a.Score >= FraudPolicy.ReviewThreshold));
            Assert.All(alerts, a => Assert.NotEmpty(a.Signals));

            var auditTimes = await db.AuditEntries.OrderBy(e => e.Id).Select(e => e.OccurredAtUtc).ToListAsync();
            Assert.NotEmpty(auditTimes);
            Assert.Equal(auditTimes.Order(), auditTimes);
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    [Fact]
    public async Task LedgerEntries_CannotBeChanged()
    {
        var options = new DbContextOptionsBuilder<BankFlowDbContext>()
            .UseSqlServer(TestConnectionStringFactory.CreateUnique()).Options;
        await using var db = new BankFlowDbContext(options);
        var entry = LedgerEntry.OpeningDeposit(Account.Open(new(Guid.NewGuid()), "USD", 10m));
        db.Attach(entry);
        db.Remove(entry);

        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
    }
}
