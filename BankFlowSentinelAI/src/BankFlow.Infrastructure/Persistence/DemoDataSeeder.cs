using BankFlow.Application.Abstractions.Identity;
using BankFlow.Domain.Accounts;
using BankFlow.Domain.Audit;
using BankFlow.Domain.Customers;
using BankFlow.Domain.Fraud;
using BankFlow.Domain.Identity;
using BankFlow.Domain.Payments;
using Microsoft.EntityFrameworkCore;

namespace BankFlow.Infrastructure.Persistence;

/// <summary>
/// Fills an empty database with fictional people and about six months of history, for local
/// development only. Balances are produced by real payments, so they always match the ledger.
/// </summary>
public sealed class DemoDataSeeder(BankFlowDbContext db, IPasswordHasher passwordHasher, TimeProvider clock)
{
    public const string CustomerEmail = "amelia@bankflow.example";
    public const string AnalystEmail = "analyst@bankflow.example";

    private readonly List<AuditEntry> _auditEntries = [];
    private int _sequence;

    public async Task SeedAsync(string password, CancellationToken cancellationToken = default)
    {
        if (await db.Users.AnyAsync(cancellationToken)) return;

        var now = clock.GetUtcNow().UtcDateTime;
        var start = now.AddDays(-175);

        var amelia = AddCustomer("Amelia Hart", CustomerEmail, password, start);
        var noah = AddCustomer("Noah Bennett", "noah@bankflow.example", password, start);
        var studio = AddCustomer("Fern Studio", "studio@bankflow.example", password, start);
        var market = AddCustomer("Corner Market", "market@bankflow.example", password, start);
        var landlord = AddCustomer("Alder Homes", "homes@bankflow.example", password, start);
        db.Users.Add(User.ForAnalyst(AnalystEmail, "Rowan Pierce", passwordHasher.Hash(password)));

        var checking = OpenAccount(amelia, AccountType.Checking, "USD", 2_400m, start);
        var savings = OpenAccount(amelia, AccountType.Savings, "USD", 6_500m, start);
        OpenAccount(amelia, AccountType.Savings, "EUR", 1_200m, start.AddDays(40));
        var noahAccount = OpenAccount(noah, AccountType.Checking, "USD", 15_800m, start);
        var studioAccount = OpenAccount(studio, AccountType.Checking, "USD", 48_000m, start);
        var marketAccount = OpenAccount(market, AccountType.Checking, "USD", 5_000m, start);
        var homesAccount = OpenAccount(landlord, AccountType.Checking, "USD", 9_000m, start);

        // Fixed seed: every fresh database gets the same history.
        var random = new Random(2026);
        for (var day = start.AddDays(1).Date; day < now.AddHours(-30); day = day.AddDays(1))
        {
            DateTime At(int hour, int minute) => DateTime.SpecifyKind(day, DateTimeKind.Utc).AddHours(hour).AddMinutes(minute);

            if (day.Day == 1) Pay(checking, homesAccount, 1_150m, "Rent", At(8, 5));
            if (day.Day == 3) Pay(checking, savings, 350m, "Monthly saving", At(9, 0));
            if (day.Day == 25) Pay(studioAccount, checking, 3_280m, "Salary", At(7, 30));
            if (day.DayOfWeek == DayOfWeek.Saturday) Pay(checking, marketAccount, random.Next(4_200, 11_800) / 100m, "Groceries", At(11, random.Next(60)));
            if (day.DayOfWeek == DayOfWeek.Wednesday && random.Next(2) == 0) Pay(checking, marketAccount, random.Next(900, 3_400) / 100m, "Lunch and coffee", At(12, random.Next(60)));
            if (day.Day == 14) Pay(noahAccount, checking, random.Next(2_500, 6_000) / 100m, "Dinner split", At(20, random.Next(60)));
        }

        // Two held payments and one resolved, so the review queue has something to show.
        Hold(noahAccount, studioAccount, 14_900m, "Urgent invoice, please release today", now.AddHours(-20));
        Hold(checking, noahAccount, Math.Round(checking.Balance.Amount * 0.95m, 2), "Car deposit", now.AddHours(-3));
        var resolved = Hold(studioAccount, homesAccount, 12_000m, "Office deposit", now.AddDays(-9));
        resolved.Alert.Resolve(true, AnalystEmail, "Confirmed with the customer by phone. Lease contract checked.", now.AddDays(-9).AddHours(2));
        db.LedgerEntries.AddRange(resolved.Payment.Execute(studioAccount, homesAccount, now.AddDays(-9).AddHours(2)));
        Audit(AnalystEmail, "alert.approved", "FraudAlert", resolved.Alert.Id.ToString(), $"{resolved.Payment.Amount} to {homesAccount.AccountNumber}; payment completed", now.AddDays(-9).AddHours(2));

        // The audit log lists entries in the order they were written, so write them in time order.
        db.AuditEntries.AddRange(_auditEntries.OrderBy(e => e.OccurredAtUtc));
        await db.SaveChangesAsync(cancellationToken);
    }

    private Customer AddCustomer(string name, string email, string password, DateTime createdAt)
    {
        var customer = Customer.Create(name, email);
        db.Customers.Add(customer);
        db.Entry(customer).Property(c => c.CreatedAtUtc).CurrentValue = createdAt;
        db.Users.Add(User.ForCustomer(customer, passwordHasher.Hash(password)));
        return customer;
    }

    private Account OpenAccount(Customer owner, AccountType type, string currency, decimal opening, DateTime createdAt)
    {
        var account = Account.Open(owner.Id, currency, opening, type);
        db.Accounts.Add(account);
        db.Entry(account).Property(a => a.CreatedAtUtc).CurrentValue = createdAt;
        db.LedgerEntries.Add(LedgerEntry.OpeningDeposit(account));
        Audit(owner.Email, "account.opened", "Account", account.Id.ToString(), $"{type} account {account.AccountNumber} with {account.Balance}", createdAt);
        return account;
    }

    private void Pay(Account from, Account to, decimal amount, string reference, DateTime at)
    {
        var payment = Payment.Create(from, to, new Money(amount, from.Balance.Currency), reference, $"demo-{++_sequence}", at);
        db.Payments.Add(payment);
        db.LedgerEntries.AddRange(payment.Execute(from, to, at));
    }

    private (Payment Payment, FraudAlert Alert) Hold(
        Account from, Account to, decimal amount, string reference, DateTime at)
    {
        var payment = Payment.Create(from, to, new Money(amount, from.Balance.Currency), reference, $"demo-{++_sequence}", at);
        var assessment = FraudPolicy.Assess(new FraudContext(
            payment.Amount, from.Balance, false, false, 0, at - from.CreatedAtUtc));
        var alert = new FraudAlert(payment, assessment, at);
        db.Payments.Add(payment);
        db.FraudAlerts.Add(alert);
        Audit("system", "payment.held", "Payment", payment.Id.ToString(), $"{payment.Amount} to {to.AccountNumber}, risk score {alert.Score}", at);
        return (payment, alert);
    }

    private void Audit(string actor, string action, string entityType, string entityId, string details, DateTime at) =>
        _auditEntries.Add(new AuditEntry(actor, action, entityType, entityId, details, at));
}
