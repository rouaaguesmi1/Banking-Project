using BankFlow.Application.Abstractions.Fraud;
using BankFlow.Application.Common;
using BankFlow.Domain.Accounts;
using BankFlow.Domain.Ai;
using BankFlow.Domain.Customers;
using BankFlow.Domain.Fraud;
using BankFlow.Domain.Payments;
using BankFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BankFlow.Infrastructure.Repositories;

public class FraudAlertRepository(BankFlowDbContext dbContext) : IFraudAlertRepository
{
    private sealed class CaseRow
    {
        public required FraudAlert Alert { get; init; }
        public required Payment Payment { get; init; }
        public required Customer Customer { get; init; }
        public required Account Account { get; init; }
        public AlertAnalysis? Analysis { get; init; }

        public FraudCase ToCase() => new(Alert, Payment, Customer, Account, Analysis);
    }

    private IQueryable<CaseRow> Cases =>
        from alert in dbContext.FraudAlerts
        join payment in dbContext.Payments on alert.PaymentId equals payment.Id
        join customer in dbContext.Customers on payment.InitiatedBy equals customer.Id
        join account in dbContext.Accounts on payment.SourceAccountId equals account.Id
        join analysis in dbContext.AlertAnalyses on alert.Id equals analysis.AlertId into analyses
        from analysis in analyses.DefaultIfEmpty()
        select new CaseRow { Alert = alert, Payment = payment, Customer = customer, Account = account, Analysis = analysis };

    public async Task AddAsync(FraudAlert alert, CancellationToken cancellationToken = default) =>
        await dbContext.FraudAlerts.AddAsync(alert, cancellationToken);

    public async Task<FraudCase?> GetCaseAsync(FraudAlertId id, CancellationToken cancellationToken = default) =>
        (await Cases.FirstOrDefaultAsync(c => c.Alert.Id == id, cancellationToken))?.ToCase();

    public async Task<PagedResult<FraudCase>> ListCasesAsync(
        bool open, PageRequest page, CancellationToken cancellationToken = default)
    {
        var cases = open
            ? Cases.Where(c => c.Alert.Status == FraudAlertStatus.Open).OrderBy(c => c.Alert.CreatedAtUtc)
            : Cases.Where(c => c.Alert.Status != FraudAlertStatus.Open).OrderByDescending(c => c.Alert.ReviewedAtUtc);

        var result = await cases.ThenBy(c => c.Alert.Id).AsNoTracking().ToPageAsync(page, cancellationToken);
        return result.Map(c => c.ToCase());
    }

    public async Task<FraudSummary> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        var groups = await dbContext.FraudAlerts
            .GroupBy(a => a.Status)
            .Select(g => new { Status = g.Key, Count = g.Count(), Oldest = g.Min(a => a.CreatedAtUtc) })
            .ToListAsync(cancellationToken);

        int Count(FraudAlertStatus status) => groups.FirstOrDefault(g => g.Status == status)?.Count ?? 0;
        return new FraudSummary(
            Count(FraudAlertStatus.Open), Count(FraudAlertStatus.Approved), Count(FraudAlertStatus.Rejected),
            groups.FirstOrDefault(g => g.Status == FraudAlertStatus.Open)?.Oldest);
    }

    public async Task AddAnalysisAsync(AlertAnalysis analysis, CancellationToken cancellationToken = default) =>
        await dbContext.AlertAnalyses.AddAsync(analysis, cancellationToken);
}
