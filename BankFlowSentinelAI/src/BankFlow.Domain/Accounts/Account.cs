using BankFlow.Domain.Common;
using BankFlow.Domain.Customers;

namespace BankFlow.Domain.Accounts;

public class Account : Entity<AccountId>
{
    public CustomerId OwnerId { get; private set; }
    public string AccountNumber { get; private set; }
    public Money Balance { get; private set; }
    public AccountStatus Status { get; private set; }
    public AccountType Type { get; private set; }

    /// <summary>True when the bank, not the customer, froze the account. Only staff can lift it.</summary>
    public bool FrozenByStaff { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    // Reserved for EF Core materialization — never call directly.
    private Account()
    {
        AccountNumber = string.Empty;
        Balance = default;
    }

    private Account(AccountId id, CustomerId ownerId, string accountNumber, Money openingBalance, AccountType type, DateTime createdAtUtc)
        : base(id)
    {
        OwnerId = ownerId;
        AccountNumber = accountNumber;
        Balance = openingBalance;
        Status = AccountStatus.Active;
        Type = type;
        CreatedAtUtc = createdAtUtc;
    }

    public static Account Open(
        CustomerId ownerId,
        string currency,
        decimal openingBalance = 0m,
        AccountType type = AccountType.Checking)
    {
        if (openingBalance < 0)
            throw new InvalidMoneyException("Opening balance cannot be negative.");

        var balance = new Money(openingBalance, currency);
        var accountNumber = GenerateAccountNumber();

        return new Account(AccountId.New(), ownerId, accountNumber, balance, type, DateTime.UtcNow);
    }

    public void Debit(Money amount)
    {
        EnsurePositive(amount);
        EnsureActive();
        EnsureSufficientFunds(amount);
        Balance -= amount;
    }

    public void Credit(Money amount)
    {
        EnsurePositive(amount);
        EnsureActive();
        Balance += amount;
    }

    public void Freeze(bool byStaff = false)
    {
        EnsureNotClosed();
        Status = AccountStatus.Frozen;

        // A customer re-freezing must never downgrade a freeze the bank placed.
        FrozenByStaff |= byStaff;
    }

    public void Activate(bool byStaff = false)
    {
        EnsureNotClosed();

        if (FrozenByStaff && !byStaff)
            throw new AccountFrozenByBankException();

        Status = AccountStatus.Active;
        FrozenByStaff = false;
    }

    public void Close()
    {
        EnsureNotClosed();

        if (FrozenByStaff)
            throw new AccountFrozenByBankException();

        if (Balance.Amount != 0)
            throw new AccountClosureException(Balance);

        Status = AccountStatus.Closed;
    }

    private static void EnsurePositive(Money amount)
    {
        if (amount.Amount <= 0)
            throw new InvalidMoneyException("Amount must be greater than zero.");
    }

    private void EnsureActive()
    {
        if (Status != AccountStatus.Active)
            throw new AccountNotActiveException(Status);
    }

    private void EnsureNotClosed()
    {
        if (Status == AccountStatus.Closed)
            throw new AccountNotActiveException(Status);
    }

    private void EnsureSufficientFunds(Money amount)
    {
        if (Balance < amount)
            throw new InsufficientFundsException(amount, Balance);
    }

    private static string GenerateAccountNumber()
    {
        // Simulated account number — not a real banking numbering scheme.
        return $"BF{Random.Shared.Next(100_000_000, 999_999_999)}";
    }
}