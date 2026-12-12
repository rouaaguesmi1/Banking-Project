using BankFlow.Application.Abstractions.Accounts;
using BankFlow.Application.Common;
using BankFlow.Domain.Accounts;
using BankFlow.Domain.Customers;

namespace BankFlow.UnitTests.TestDoubles;

public sealed class FakeLedgerRepository : ILedgerRepository
{
    public List<LedgerEntry> Entries { get; } = [];

    public Task AddRangeAsync(IEnumerable<LedgerEntry> entries, CancellationToken cancellationToken = default)
    {
        Entries.AddRange(entries);
        return Task.CompletedTask;
    }

    // Queries are covered by the integration tests, against a real database.
    public Task<PagedResult<LedgerLine>> ListAsync(
        CustomerId ownerId, AccountId? accountId, PageRequest page, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<IReadOnlyList<CashFlowMonth>> GetCashFlowAsync(
        CustomerId ownerId, DateTime fromUtc, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
}
