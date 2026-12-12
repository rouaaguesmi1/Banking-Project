using BankFlow.Domain.Accounts;

namespace BankFlow.Domain.Fraud;

/// <summary>Everything the policy needs to know about a payment, gathered before it is assessed.</summary>
public sealed record FraudContext(
    Money Amount,
    Money SourceBalance,
    bool IsOwnAccountTransfer,
    bool HasPaidRecipientBefore,
    int PaymentsInLastTenMinutes,
    TimeSpan SourceAccountAge);

public sealed record FraudSignal(string Code, string Description, int Points);

public sealed record FraudAssessment(int Score, IReadOnlyList<FraudSignal> Signals)
{
    public bool RequiresReview => Score >= FraudPolicy.ReviewThreshold;
}

/// <summary>
/// Deterministic, explainable fraud scoring. The same input always gives the same answer,
/// and this — never the AI model — decides whether a payment is held.
/// </summary>
public static class FraudPolicy
{
    public const int ReviewThreshold = 50;
    public const decimal LargeAmount = 10_000m;
    public const decimal NotableNewRecipientAmount = 2_000m;
    public const int RapidPaymentCount = 4;

    public static FraudAssessment Assess(FraudContext context)
    {
        // Moving money between your own accounts cannot take it out of your hands.
        if (context.IsOwnAccountTransfer)
            return new FraudAssessment(0, []);

        var signals = new List<FraudSignal>();
        var amount = context.Amount.Amount;

        if (amount >= LargeAmount)
            signals.Add(new("large-amount", $"Amount is {new Money(LargeAmount, context.Amount.Currency)} or more", 50));

        if (!context.HasPaidRecipientBefore)
            signals.Add(amount >= NotableNewRecipientAmount
                ? new("new-recipient-notable", "First payment to this recipient, for a notable amount", 35)
                : new("new-recipient", "First payment to this recipient", 10));

        if (context.PaymentsInLastTenMinutes >= RapidPaymentCount)
            signals.Add(new("rapid-payments", $"{context.PaymentsInLastTenMinutes} other payments in the last 10 minutes", 40));

        if (context.SourceBalance.Amount > 0 && amount >= 500m && amount >= context.SourceBalance.Amount * 0.9m)
            signals.Add(new("drains-account", "Takes 90% or more of the available balance", 25));

        if (context.SourceAccountAge < TimeSpan.FromDays(1) && amount >= 1_000m)
            signals.Add(new("new-account", "Source account was opened less than 24 hours ago", 15));

        return new FraudAssessment(Math.Min(100, signals.Sum(s => s.Points)), signals);
    }
}
