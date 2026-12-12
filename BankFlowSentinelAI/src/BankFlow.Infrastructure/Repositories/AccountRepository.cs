using BankFlow.Application.Abstractions.Accounts;
using BankFlow.Domain.Accounts;
using BankFlow.Domain.Customers;
using BankFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BankFlow.Infrastructure.Repositories;

public class AccountRepository : IAccountRepository
{
    private readonly BankFlowDbContext _dbContext;

    public AccountRepository(BankFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AddAsync(Account account, CancellationToken cancellationToken = default)
    {
        await _dbContext.Accounts.AddAsync(account, cancellationToken);
    }

    public Task<Account?> GetByIdAsync(AccountId id, CancellationToken cancellationToken = default)
    {
        return _dbContext.Accounts.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
    }

    public Task<Account?> GetByAccountNumberAsync(string accountNumber, CancellationToken cancellationToken = default)
    {
        return _dbContext.Accounts.FirstOrDefaultAsync(a => a.AccountNumber == accountNumber, cancellationToken);
    }

    public async Task<IReadOnlyList<Account>> ListByOwnerAsync(CustomerId ownerId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Accounts
            .Where(a => a.OwnerId == ownerId)
            .OrderBy(a => a.CreatedAtUtc).ThenBy(a => a.Type).ThenBy(a => a.AccountNumber)
            .ToListAsync(cancellationToken);
    }
}
