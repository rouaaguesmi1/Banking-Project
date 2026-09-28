using BankFlow.Application.Abstractions;

namespace BankFlow.Infrastructure.Persistence;

public class UnitOfWork : IUnitOfWork
{
    private readonly BankFlowDbContext _dbContext;

    public UnitOfWork(BankFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}