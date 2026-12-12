using BankFlow.Application.Abstractions;
using BankFlow.Application.Common;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace BankFlow.Infrastructure.Persistence;

public class UnitOfWork : IUnitOfWork
{
    private const int UniqueIndexViolation = 2601;
    private const int UniqueConstraintViolation = 2627;
    private const int DeadlockVictim = 1205;

    private readonly BankFlowDbContext _dbContext;

    public UnitOfWork(BankFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Another request changed the same account, payment, or alert first. Nothing was saved.
            throw new ConflictException("Something changed while this was processing. Nothing was saved. Try again.");
        }
        catch (DbUpdateException ex) when (
            ex.InnerException is SqlException { Number: UniqueIndexViolation or UniqueConstraintViolation or DeadlockVictim })
        {
            throw new ConflictException("This conflicts with another request. Nothing was saved. Try again.");
        }
    }
}
