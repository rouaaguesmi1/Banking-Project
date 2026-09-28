namespace BankFlow.Application.Abstractions;

/// <summary>
/// Commits changes tracked by repositories as a single atomic operation.
/// Critical for payment flows: multiple repository writes, one commit.
/// </summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}