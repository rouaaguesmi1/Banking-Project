using BankFlow.Domain.Accounts;
using BankFlow.Domain.Customers;
using BankFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BankFlow.IntegrationTests.Persistence;

public class AccountRepositoryTests : IDisposable
{
    private readonly string _connectionString;
    private readonly BankFlowDbContext _dbContext;

    public AccountRepositoryTests()
    {
        _connectionString = TestConnectionStringFactory.CreateUnique();

        var options = new DbContextOptionsBuilder<BankFlowDbContext>()
            .UseSqlServer(_connectionString)
            .Options;

        _dbContext = new BankFlowDbContext(options);
        _dbContext.Database.EnsureCreated();
    }

    [Fact]
    public async Task AddAndRetrieve_Account_RoundTripsMoneyAndStatusCorrectly()
    {
        var customer = Customer.Create("Jane Doe", "jane@example.com");
        var account = Account.Open(customer.Id, "USD", 250.75m);

        _dbContext.Customers.Add(customer);
        _dbContext.Accounts.Add(account);
        await _dbContext.SaveChangesAsync();

        await using var freshContext = new BankFlowDbContext(
            new DbContextOptionsBuilder<BankFlowDbContext>().UseSqlServer(_connectionString).Options);

        var loaded = await freshContext.Accounts.FirstOrDefaultAsync(a => a.Id == account.Id);

        Assert.NotNull(loaded);
        Assert.Equal(250.75m, loaded!.Balance.Amount);
        Assert.Equal("USD", loaded.Balance.Currency);
        Assert.Equal(AccountStatus.Active, loaded.Status);
        Assert.Equal(account.AccountNumber, loaded.AccountNumber);
    }

    public void Dispose()
    {
        try
        {
            _dbContext.Database.EnsureDeleted();
        }
        catch
        {
            // Best-effort cleanup — never let teardown failure mask a real test failure.
        }
        finally
        {
            _dbContext.Dispose();
        }
    }
}