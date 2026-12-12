using BankFlow.Domain.Accounts;
using BankFlow.Domain.Fraud;

namespace BankFlow.UnitTests.Domain.Fraud;

public class FraudPolicyTests
{
    private static FraudContext Context(
        decimal amount, decimal balance = 100_000m, bool own = false, bool known = true, int recent = 0, int ageDays = 100) =>
        new(new Money(amount, "USD"), new Money(balance, "USD"), own, known, recent, TimeSpan.FromDays(ageDays));

    [Fact]
    public void SmallPaymentToKnownRecipient_HasNoRisk()
    {
        var result = FraudPolicy.Assess(Context(50m));

        Assert.Equal(0, result.Score);
        Assert.False(result.RequiresReview);
    }

    [Theory]
    [InlineData(9_999.99, false)]
    [InlineData(10_000, true)]
    public void LargeAmount_IsHeldFromTheThreshold(decimal amount, bool held) =>
        Assert.Equal(held, FraudPolicy.Assess(Context(amount)).RequiresReview);

    [Fact]
    public void FirstSmallPaymentToNewRecipient_IsNotHeld() =>
        Assert.False(FraudPolicy.Assess(Context(40m, known: false)).RequiresReview);

    [Fact]
    public void NewRecipientTakingMostOfTheBalance_IsHeld()
    {
        var result = FraudPolicy.Assess(Context(2_800m, balance: 3_000m, known: false));

        Assert.True(result.RequiresReview);
        Assert.Contains(result.Signals, s => s.Code == "drains-account");
    }

    [Fact]
    public void BurstOfPaymentsToNewRecipients_IsHeld() =>
        Assert.True(FraudPolicy.Assess(Context(40m, known: false, recent: 4)).RequiresReview);

    [Fact]
    public void OwnAccountTransfer_IsNeverHeld() =>
        Assert.False(FraudPolicy.Assess(Context(90_000m, own: true, known: false, recent: 50)).RequiresReview);

    [Fact]
    public void Score_IsCappedAt100() =>
        Assert.Equal(100, FraudPolicy.Assess(Context(50_000m, 50_000m, known: false, recent: 9, ageDays: 0)).Score);
}
