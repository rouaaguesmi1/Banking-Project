using BankFlow.Application.Abstractions.Accounts;
using BankFlow.Application.Common;
using BankFlow.Domain.Accounts;
using BankFlow.Domain.Customers;
using BankFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BankFlow.Infrastructure.Repositories;

public class LedgerRepository(BankFlowDbContext dbContext) : ILedgerRepository
{
    public Task AddRangeAsync(IEnumerable<LedgerEntry> entries, CancellationToken cancellationToken = default) =>
        dbContext.LedgerEntries.AddRangeAsync(entries, cancellationToken);

    public async Task<PagedResult<LedgerLine>> ListAsync(
        CustomerId ownerId, AccountId? accountId, PageRequest page, CancellationToken cancellationToken = default)
    {
        var query =
            from entry in dbContext.LedgerEntries.AsNoTracking()
            join account in dbContext.Accounts on entry.AccountId equals account.Id
            where account.OwnerId == ownerId
            select new { entry, account.Id, account.AccountNumber };

        if (accountId is { } id)
            query = query.Where(x => x.Id == id);

        var result = await query
            .OrderByDescending(x => x.entry.OccurredAtUtc).ThenBy(x => x.entry.Id)
            .ToPageAsync(page, cancellationToken);
        return result.Map(x => new LedgerLine(x.entry, x.AccountNumber));
    }

    public async Task<IReadOnlyList<CashFlowMonth>> GetCashFlowAsync(
        CustomerId ownerId, DateTime fromUtc, CancellationToken cancellationToken = default)
    {
        var rows = await (
            from entry in dbContext.LedgerEntries
            join account in dbContext.Accounts on entry.AccountId equals account.Id
            where account.OwnerId == ownerId && !entry.IsInternal && entry.OccurredAtUtc >= fromUtc
            group entry by new { entry.OccurredAtUtc.Year, entry.OccurredAtUtc.Month, entry.Amount.Currency } into month
            select new
            {
                month.Key.Year,
                month.Key.Month,
                month.Key.Currency,
                MoneyIn = month.Sum(e => e.Direction == LedgerDirection.Credit ? e.Amount.Amount : 0m),
                MoneyOut = month.Sum(e => e.Direction == LedgerDirection.Debit ? e.Amount.Amount : 0m)
            }).ToListAsync(cancellationToken);

        return [.. rows.Select(r => new CashFlowMonth(r.Year, r.Month, r.Currency, r.MoneyIn, r.MoneyOut))];
    }
}
