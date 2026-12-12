using BankFlow.Application.Common;
using BankFlow.Domain.Accounts;
using BankFlow.Domain.Customers;

namespace BankFlow.Application.Abstractions.Accounts;

public sealed record LedgerLine(LedgerEntry Entry, string AccountNumber);

public sealed record CashFlowMonth(int Year, int Month, string Currency, decimal MoneyIn, decimal MoneyOut);

public interface ILedgerRepository
{
    Task AddRangeAsync(IEnumerable<LedgerEntry> entries, CancellationToken cancellationToken = default);

    /// <summary>Newest first, across all of the customer's accounts or a single one.</summary>
    Task<PagedResult<LedgerLine>> ListAsync(
        CustomerId ownerId, AccountId? accountId, PageRequest page, CancellationToken cancellationToken = default);

    /// <summary>Monthly totals, leaving out transfers between the customer's own accounts.</summary>
    Task<IReadOnlyList<CashFlowMonth>> GetCashFlowAsync(
        CustomerId ownerId, DateTime fromUtc, CancellationToken cancellationToken = default);
}
