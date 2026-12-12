using BankFlow.Application.Abstractions.Fraud;
using BankFlow.Application.Accounts.Dtos;
using BankFlow.Application.Payments;
using BankFlow.Domain.Ai;
using BankFlow.Domain.Fraud;

namespace BankFlow.Application.Fraud;

/// <param name="Model">Null when the built-in rules wrote the text because no AI model was available.</param>
public sealed record AlertAnalysisDto(string Summary, string Suggestion, string? Model, DateTime GeneratedAtUtc)
{
    public static AlertAnalysisDto FromDomain(AlertAnalysis analysis) =>
        new(analysis.Summary, analysis.Suggestion.ToString(), analysis.Model, analysis.GeneratedAtUtc);
}

public sealed record FraudCaseDto(
    Guid Id,
    int Score,
    IReadOnlyList<FraudSignal> Signals,
    string Status,
    DateTime CreatedAtUtc,
    string? ReviewedBy,
    string? ReviewNote,
    DateTime? ReviewedAtUtc,
    string CustomerName,
    string CustomerEmail,
    DateTime CustomerSinceUtc,
    PaymentDto Payment,
    AccountDto SourceAccount,
    AlertAnalysisDto? Analysis)
{
    public static FraudCaseDto From(FraudCase c) => new(
        c.Alert.Id.Value,
        c.Alert.Score,
        c.Alert.Signals,
        c.Alert.Status.ToString(),
        c.Alert.CreatedAtUtc,
        c.Alert.ReviewedBy,
        c.Alert.ReviewNote,
        c.Alert.ReviewedAtUtc,
        c.Customer.FullName,
        c.Customer.Email,
        c.Customer.CreatedAtUtc,
        PaymentDto.FromDomain(c.Payment),
        AccountDto.FromDomain(c.SourceAccount),
        c.Analysis is null ? null : AlertAnalysisDto.FromDomain(c.Analysis));
}
