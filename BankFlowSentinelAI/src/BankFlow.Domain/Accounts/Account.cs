using BankFlow.Domain.Common;
using BankFlow.Domain.Customers;

namespace BankFlow.Domain.Accounts;

public class Account : Entity<AccountId>
{
    public CustomerId OwnerId { get; private set; }
    public string AccountNumber { get; private set; }
    public Money Balance { get; private set; }
    public AccountStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    // Reserved for EF Core materialization — never call directly.
    private Account()
    {
        AccountNumber = string.Empty;
        Balance = default;
    }

    private Account(AccountId id, CustomerId ownerId, string accountNumber, Money openingBalance, DateTime createdAtUtc)
        : base(id)
    {
        OwnerId = ownerId;
        AccountNumber = accountNumber;
        Balance = openingBalance;
        Status = AccountStatus.Active;
        CreatedAtUtc = createdAtUtc;
    }

    public static Account Open(CustomerId ownerId, string currency, decimal openingBalance = 0m)
    {
        if (openingBalance < 0)
            throw new InvalidMoneyException("Opening balance cannot be negative.");

        var balance = new Money(openingBalance, currency);
        var accountNumber = GenerateAccountNumber();

        return new Account(AccountId.New(), ownerId, accountNumber, balance, DateTime.UtcNow);
    }

    public void Debit(Money amount)
    {
        EnsureActive();
        EnsureSufficientFunds(amount);
        Balance -= amount;
    }

    public void Credit(Money amount)
    {
        EnsureActive();
        Balance += amount;
    }

    public void Freeze()
    {
        EnsureNotClosed();
        Status = AccountStatus.Frozen;
    }

    public void Activate()
    {
        EnsureNotClosed();
        Status = AccountStatus.Active;
    }

    public void Close()
    {
        if (Balance.Amount != 0)
            throw new AccountClosureException(Id, Balance);

        Status = AccountStatus.Closed;
    }

    private void EnsureActive()
    {
        if (Status != AccountStatus.Active)
            throw new AccountNotActiveException(Id, Status);
    }

    private void EnsureNotClosed()
    {
        if (Status == AccountStatus.Closed)
            throw new AccountNotActiveException(Id, Status);
    }

    private void EnsureSufficientFunds(Money amount)
    {
        if (Balance < amount)
            throw new InsufficientFundsException(Id, amount, Balance);
    }

    private static string GenerateAccountNumber()
    {
        // Simulated account number — not a real banking numbering scheme.
        return $"BF{Random.Shared.Next(100_000_000, 999_999_999)}";
    }
}