using BankFlow.Domain.Accounts;
using BankFlow.Domain.Customers;
using Xunit;

namespace BankFlow.UnitTests.Domain.Accounts;

public class AccountTests
{
    private static CustomerId AnyCustomerId() => CustomerId.New();

    [Fact]
    public void Open_WithNonNegativeOpeningBalance_CreatesActiveAccount()
    {
        var account = Account.Open(AnyCustomerId(), "USD", 100m);

        Assert.Equal(AccountStatus.Active, account.Status);
        Assert.Equal(100m, account.Balance.Amount);
        Assert.Equal("USD", account.Balance.Currency);
        Assert.NotEmpty(account.AccountNumber);
    }

    [Fact]
    public void Open_WithNegativeOpeningBalance_ThrowsInvalidMoneyException()
    {
        Assert.Throws<InvalidMoneyException>(() => Account.Open(AnyCustomerId(), "USD", -1m));
    }

    [Fact]
    public void Debit_WithSufficientFunds_ReducesBalance()
    {
        var account = Account.Open(AnyCustomerId(), "USD", 100m);

        account.Debit(new Money(40m, "USD"));

        Assert.Equal(60m, account.Balance.Amount);
    }

    [Fact]
    public void Debit_WithInsufficientFunds_ThrowsInsufficientFundsException()
    {
        var account = Account.Open(AnyCustomerId(), "USD", 30m);

        Assert.Throws<InsufficientFundsException>(() => account.Debit(new Money(40m, "USD")));
    }

    [Fact]
    public void Debit_OnFrozenAccount_ThrowsAccountNotActiveException()
    {
        var account = Account.Open(AnyCustomerId(), "USD", 100m);
        account.Freeze();

        Assert.Throws<AccountNotActiveException>(() => account.Debit(new Money(10m, "USD")));
    }

    [Fact]
    public void Credit_OnActiveAccount_IncreasesBalance()
    {
        var account = Account.Open(AnyCustomerId(), "USD", 100m);

        account.Credit(new Money(50m, "USD"));

        Assert.Equal(150m, account.Balance.Amount);
    }

    [Fact]
    public void Close_WithZeroBalance_SetsStatusClosed()
    {
        var account = Account.Open(AnyCustomerId(), "USD", 0m);

        account.Close();

        Assert.Equal(AccountStatus.Closed, account.Status);
    }

    [Fact]
    public void Close_WithNonZeroBalance_ThrowsAccountClosureException()
    {
        var account = Account.Open(AnyCustomerId(), "USD", 10m);

        Assert.Throws<AccountClosureException>(() => account.Close());
    }
}