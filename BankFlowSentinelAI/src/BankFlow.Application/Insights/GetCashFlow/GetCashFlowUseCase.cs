using BankFlow.Application.Abstractions.Accounts;
using BankFlow.Application.Abstractions.Identity;
using BankFlow.Application.Common;

namespace BankFlow.Application.Insights.GetCashFlow;

public sealed record GetCashFlowRequest(int Months);

public sealed class GetCashFlowUseCase(ILedgerRepository ledger, ICurrentUser currentUser, TimeProvider clock)
    : IUseCase<GetCashFlowRequest, IReadOnlyList<CashFlowMonth>>
{
    /// <summary>Returns every month in range for each currency used, including months with no activity.</summary>
    public async Task<IReadOnlyList<CashFlowMonth>> ExecuteAsync(
        GetCashFlowRequest request, CancellationToken cancellationToken = default)
    {
        var months = Math.Clamp(request.Months, 1, 12);
        var now = clock.GetUtcNow().UtcDateTime;
        var first = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(1 - months);

        var rows = await ledger.GetCashFlowAsync(currentUser.RequireCustomer(), first, cancellationToken);
        var byKey = rows.ToDictionary(r => (r.Currency, r.Year, r.Month));

        return
        [
            .. from currency in rows.Select(r => r.Currency).Distinct().Order()
               from offset in Enumerable.Range(0, months)
               let month = first.AddMonths(offset)
               select byKey.GetValueOrDefault((currency, month.Year, month.Month))
                   ?? new CashFlowMonth(month.Year, month.Month, currency, 0m, 0m)
        ];
    }
}
