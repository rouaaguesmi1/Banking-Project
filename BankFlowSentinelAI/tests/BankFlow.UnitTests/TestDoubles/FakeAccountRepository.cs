using BankFlow.Application.Abstractions.Accounts;
using BankFlow.Domain.Accounts;
using BankFlow.Domain.Customers;

namespace BankFlow.UnitTests.TestDoubles;

public sealed class FakeAccountRepository : IAccountRepository
{
    private readonly Dictionary<AccountId, Account> _accounts = new();

    public Task AddAsync(Account account, CancellationToken cancellationToken = default)
    {
        _accounts[account.Id] = account;
        return Task.CompletedTask;
    }

    public Task<Account?> GetByIdAsync(AccountId id, CancellationToken cancellationToken = default)
    {
        _accounts.TryGetValue(id, out var account);
        return Task.FromResult(account);
    }

    public Task<Account?> GetByAccountNumberAsync(string accountNumber, CancellationToken cancellationToken = default)
    {
        var account = _accounts.Values.FirstOrDefault(a => a.AccountNumber == accountNumber);
        return Task.FromResult(account);
    }

    public Task<IReadOnlyList<Account>> ListByOwnerAsync(CustomerId ownerId, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<Account> owned = _accounts.Values.Where(a => a.OwnerId == ownerId).ToList();
        return Task.FromResult(owned);
    }
}
