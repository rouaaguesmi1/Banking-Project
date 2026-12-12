using BankFlow.Domain.Fraud;

namespace BankFlow.Domain.Ai;

public enum AnalysisSuggestion
{
    Approve,
    Reject,
    AskCustomer
}

/// <summary>
/// Advice about a fraud alert. Stored apart from the alert on purpose: nothing here can change
/// an alert, a payment, or a balance.
/// </summary>
public class AlertAnalysis
{
    public FraudAlertId AlertId { get; private set; }
    public string Summary { get; private set; }
    public AnalysisSuggestion Suggestion { get; private set; }

    /// <summary>Model name, or null when the text came from the built-in rules instead of a model.</summary>
    public string? Model { get; private set; }
    public DateTime GeneratedAtUtc { get; private set; }

    // Reserved for EF Core materialization — never call directly.
    private AlertAnalysis()
    {
        Summary = string.Empty;
    }

    public AlertAnalysis(FraudAlertId alertId, string summary, AnalysisSuggestion suggestion, string? model, DateTime nowUtc)
    {
        AlertId = alertId;
        Summary = summary;
        Suggestion = suggestion;
        Model = model;
        GeneratedAtUtc = nowUtc;
    }

    public void Replace(string summary, AnalysisSuggestion suggestion, string? model, DateTime nowUtc)
    {
        Summary = summary;
        Suggestion = suggestion;
        Model = model;
        GeneratedAtUtc = nowUtc;
    }
}
