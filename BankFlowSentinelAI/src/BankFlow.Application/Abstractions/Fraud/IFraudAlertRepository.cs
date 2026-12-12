using BankFlow.Application.Common;
using BankFlow.Domain.Accounts;
using BankFlow.Domain.Ai;
using BankFlow.Domain.Customers;
using BankFlow.Domain.Fraud;
using BankFlow.Domain.Payments;

namespace BankFlow.Application.Abstractions.Fraud;

/// <summary>An alert together with everything an analyst needs to decide on it.</summary>
public sealed record FraudCase(
    FraudAlert Alert, Payment Payment, Customer Customer, Account SourceAccount, AlertAnalysis? Analysis);

public sealed record FraudSummary(int OpenCount, int ApprovedCount, int RejectedCount, DateTime? OldestOpenUtc);

public interface IFraudAlertRepository
{
    Task AddAsync(FraudAlert alert, CancellationToken cancellationToken = default);
    Task<FraudCase?> GetCaseAsync(FraudAlertId id, CancellationToken cancellationToken = default);

    /// <summary>Open alerts come oldest first, as a queue; resolved ones newest first.</summary>
    Task<PagedResult<FraudCase>> ListCasesAsync(bool open, PageRequest page, CancellationToken cancellationToken = default);

    Task<FraudSummary> GetSummaryAsync(CancellationToken cancellationToken = default);
    Task AddAnalysisAsync(AlertAnalysis analysis, CancellationToken cancellationToken = default);
}
