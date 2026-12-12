using BankFlow.Domain.Accounts;
using BankFlow.Domain.Customers;

namespace BankFlow.UnitTests.Domain.Accounts;

public class AccountFreezeTests
{
    private static Account OpenAccount(decimal balance = 100m) => Account.Open(CustomerId.New(), "USD", balance);

    [Fact]
    public void Activate_AfterOwnFreeze_Works()
    {
        var account = OpenAccount();
        account.Freeze();

        account.Activate();

        Assert.Equal(AccountStatus.Active, account.Status);
    }

    [Fact]
    public void Activate_ByCustomer_AfterStaffFreeze_Throws()
    {
        var account = OpenAccount();
        account.Freeze(byStaff: true);

        Assert.Throws<AccountFrozenByBankException>(() => account.Activate());
        Assert.Equal(AccountStatus.Frozen, account.Status);
    }

    [Fact]
    public void Freeze_ByCustomer_DoesNotDowngradeStaffFreeze()
    {
        var account = OpenAccount();
        account.Freeze(byStaff: true);

        account.Freeze();

        Assert.Throws<AccountFrozenByBankException>(() => account.Activate());
    }

    [Fact]
    public void Close_WhileFrozenByStaff_Throws()
    {
        var account = OpenAccount(0m);
        account.Freeze(byStaff: true);

        Assert.Throws<AccountFrozenByBankException>(() => account.Close());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void DebitAndCredit_RejectNonPositiveAmounts(decimal amount)
    {
        var account = OpenAccount();

        Assert.Throws<InvalidMoneyException>(() => account.Debit(new Money(amount, "USD")));
        Assert.Throws<InvalidMoneyException>(() => account.Credit(new Money(amount, "USD")));
        Assert.Equal(100m, account.Balance.Amount);
    }
}
