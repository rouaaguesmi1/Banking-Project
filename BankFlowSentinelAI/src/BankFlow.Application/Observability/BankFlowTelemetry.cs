using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace BankFlow.Application.Observability;

/// <summary>
/// Business metrics and traces, built only on .NET's own diagnostics types so this layer knows nothing
/// about where they are sent. Tags hold a few fixed values: never an id, an email, or an amount.
/// </summary>
public sealed class BankFlowTelemetry
{
    public const string Name = "BankFlow";

    public static readonly ActivitySource Activities = new(Name);

    private readonly Counter<long> _payments;
    private readonly Counter<long> _fraudDecisions;
    private readonly Counter<long> _failedSignIns;
    private readonly Histogram<double> _aiDuration;

    public BankFlowTelemetry(IMeterFactory meterFactory)
    {
        var meter = meterFactory.Create(Name);
        _payments = meter.CreateCounter<long>("bankflow.payments", "{payment}", "New payments by outcome");
        _fraudDecisions = meter.CreateCounter<long>("bankflow.fraud.decisions", "{decision}", "Analyst decisions on held payments");
        _failedSignIns = meter.CreateCounter<long>("bankflow.signin.failures", "{attempt}", "Rejected sign-in attempts");
        _aiDuration = meter.CreateHistogram<double>("bankflow.ai.duration", "s", "Time to produce an AI answer, including fallbacks");
    }

    public void PaymentCreated(string status) => _payments.Add(1, new KeyValuePair<string, object?>("status", status));

    public void FraudDecided(bool approved) =>
        _fraudDecisions.Add(1, new KeyValuePair<string, object?>("decision", approved ? "approved" : "rejected"));

    public void SignInFailed() => _failedSignIns.Add(1);

    /// <param name="usedModel">False when the reply was missing or failed validation and rules wrote the answer.</param>
    public void AiAnswered(string feature, bool usedModel, TimeSpan elapsed) =>
        _aiDuration.Record(elapsed.TotalSeconds,
            new KeyValuePair<string, object?>("feature", feature),
            new KeyValuePair<string, object?>("source", usedModel ? "model" : "fallback"));
}
