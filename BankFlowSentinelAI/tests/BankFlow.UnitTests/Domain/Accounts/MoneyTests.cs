using BankFlow.Domain.Accounts;
using Xunit;

namespace BankFlow.UnitTests.Domain.Accounts;

public class MoneyTests
{
    [Fact]
    public void Constructor_WithValidAmountAndCurrency_CreatesMoney()
    {
        var money = new Money(100.50m, "usd");

        Assert.Equal(100.50m, money.Amount);
        Assert.Equal("USD", money.Currency);
    }

    [Theory]
    [InlineData("")]
    [InlineData("US")]
    [InlineData("USDD")]
    public void Constructor_WithInvalidCurrency_ThrowsInvalidMoneyException(string currency)
    {
        Assert.Throws<InvalidMoneyException>(() => new Money(10m, currency));
    }

    [Fact]
    public void Addition_WithSameCurrency_ReturnsSum()
    {
        var a = new Money(50m, "USD");
        var b = new Money(25m, "USD");

        var result = a + b;

        Assert.Equal(75m, result.Amount);
        Assert.Equal("USD", result.Currency);
    }

    [Fact]
    public void Addition_WithDifferentCurrency_ThrowsCurrencyMismatchException()
    {
        var a = new Money(50m, "USD");
        var b = new Money(25m, "EUR");

        Assert.Throws<CurrencyMismatchException>(() => a + b);
    }

    [Fact]
    public void Subtraction_WithSameCurrency_ReturnsDifference()
    {
        var a = new Money(50m, "USD");
        var b = new Money(20m, "USD");

        var result = a - b;

        Assert.Equal(30m, result.Amount);
    }

    [Fact]
    public void GreaterThan_ComparesAmountsCorrectly()
    {
        var a = new Money(50m, "USD");
        var b = new Money(20m, "USD");

        Assert.True(a > b);
        Assert.False(b > a);
    }

    [Fact]
    public void Equality_SameAmountAndCurrency_AreEqual()
    {
        var a = new Money(50m, "USD");
        var b = new Money(50m, "USD");

        Assert.Equal(a, b);
        Assert.True(a == b);
    }
}