using BankFlow.Domain.Accounts;
using BankFlow.Domain.Customers;
using BankFlow.Domain.Payments;

namespace BankFlow.UnitTests.Domain.Payments;

public class PaymentTests
{
    private static readonly DateTime Now = new(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);
    private readonly Account _source = Account.Open(CustomerId.New(), "USD", 100m);
    private readonly Account _destination = Account.Open(CustomerId.New(), "USD", 20m);

    private Payment Create(decimal amount = 30m) =>
        Payment.Create(_source, _destination, new Money(amount, "USD"), "Lunch", "key-1", Now);

    [Fact]
    public void Execute_MovesMoneyAndWritesBalancedEntries()
    {
        var payment = Create();

        var entries = payment.Execute(_source, _destination, Now);

        Assert.Equal(PaymentStatus.Completed, payment.Status);
        Assert.Equal(70m, _source.Balance.Amount);
        Assert.Equal(50m, _destination.Balance.Amount);

        var debit = Assert.Single(entries, e => e.Direction == LedgerDirection.Debit);
        var credit = Assert.Single(entries, e => e.Direction == LedgerDirection.Credit);
        Assert.Equal(debit.Amount, credit.Amount);
        Assert.Equal(70m, debit.BalanceAfter);
        Assert.Equal(50m, credit.BalanceAfter);
    }

    [Fact]
    public void Execute_Twice_ThrowsAndMovesNothingMore()
    {
        var payment = Create();
        payment.Execute(_source, _destination, Now);

        Assert.Throws<InvalidPaymentException>(() => payment.Execute(_source, _destination, Now));
        Assert.Equal(70m, _source.Balance.Amount);
    }

    [Fact]
    public void Execute_WhenDestinationWasFrozenMeanwhile_LeavesBothBalancesUntouched()
    {
        var payment = Create();
        _destination.Freeze();

        Assert.Throws<InvalidPaymentException>(() => payment.Execute(_source, _destination, Now));
        Assert.Equal(100m, _source.Balance.Amount);
        Assert.Equal(20m, _destination.Balance.Amount);
        Assert.Equal(PaymentStatus.UnderReview, payment.Status);
    }

    [Fact]
    public void Execute_AfterRejection_Throws()
    {
        var payment = Create();
        payment.Reject("No");

        Assert.Throws<InvalidPaymentException>(() => payment.Execute(_source, _destination, Now));
        Assert.Equal(100m, _source.Balance.Amount);
    }

    [Fact]
    public void Create_WithMoreThanTheBalance_Throws() =>
        Assert.Throws<InsufficientFundsException>(() => Create(100.01m));

    [Fact]
    public void Create_ToTheSameAccount_Throws() =>
        Assert.Throws<InvalidPaymentException>(() =>
            Payment.Create(_source, _source, new Money(1m, "USD"), null, "key-1", Now));

    [Fact]
    public void Create_AcrossCurrencies_Throws()
    {
        var euros = Account.Open(CustomerId.New(), "EUR", 0m);

        Assert.Throws<CurrencyMismatchException>(() =>
            Payment.Create(_source, euros, new Money(1m, "USD"), null, "key-1", Now));
    }
}
