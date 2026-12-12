using BankFlow.Domain.Common;
using BankFlow.Domain.Payments;

namespace BankFlow.Domain.Fraud;

public readonly record struct FraudAlertId(Guid Value)
{
    public static FraudAlertId New() => new(Guid.NewGuid());
    public override string ToString() => Value.ToString();
}

public enum FraudAlertStatus
{
    Open,
    Approved,
    Rejected
}

public sealed class FraudAlertAlreadyResolvedException : DomainException
{
    public FraudAlertAlreadyResolvedException() : base("This alert has already been resolved.") { }
}

/// <summary>A held payment waiting for, or resolved by, a human decision.</summary>
public class FraudAlert : Entity<FraudAlertId>
{
    private List<FraudSignal> _signals = [];

    public PaymentId PaymentId { get; private set; }
    public int Score { get; private set; }
    public IReadOnlyList<FraudSignal> Signals => _signals;
    public FraudAlertStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    public string? ReviewedBy { get; private set; }
    public string? ReviewNote { get; private set; }
    public DateTime? ReviewedAtUtc { get; private set; }

    // Reserved for EF Core materialization — never call directly.
    private FraudAlert() { }

    public FraudAlert(Payment payment, FraudAssessment assessment, DateTime nowUtc)
        : base(FraudAlertId.New())
    {
        PaymentId = payment.Id;
        Score = assessment.Score;
        _signals = [.. assessment.Signals];
        Status = FraudAlertStatus.Open;
        CreatedAtUtc = nowUtc;
    }

    public void Resolve(bool approved, string reviewedBy, string note, DateTime nowUtc)
    {
        if (Status != FraudAlertStatus.Open)
            throw new FraudAlertAlreadyResolvedException();

        Status = approved ? FraudAlertStatus.Approved : FraudAlertStatus.Rejected;
        ReviewedBy = reviewedBy;
        ReviewNote = note;
        ReviewedAtUtc = nowUtc;
    }
}
