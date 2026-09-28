using BankFlow.Domain.Customers;
using BankFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BankFlow.IntegrationTests.Persistence;

public class CustomerRepositoryTests : IDisposable
{
    private readonly string _connectionString;
    private readonly BankFlowDbContext _dbContext;

    public CustomerRepositoryTests()
    {
        _connectionString = TestConnectionStringFactory.CreateUnique();

        var options = new DbContextOptionsBuilder<BankFlowDbContext>()
            .UseSqlServer(_connectionString)
            .Options;

        _dbContext = new BankFlowDbContext(options);
        _dbContext.Database.EnsureCreated();
    }

    [Fact]
    public async Task AddAndRetrieve_Customer_RoundTripsCorrectly()
    {
        var customer = Customer.Create("Jane Doe", "jane@example.com");

        _dbContext.Customers.Add(customer);
        await _dbContext.SaveChangesAsync();

        await using var freshContext = new BankFlowDbContext(
            new DbContextOptionsBuilder<BankFlowDbContext>().UseSqlServer(_connectionString).Options);

        var loaded = await freshContext.Customers.FirstOrDefaultAsync(c => c.Id == customer.Id);

        Assert.NotNull(loaded);
        Assert.Equal("Jane Doe", loaded!.FullName);
        Assert.Equal("jane@example.com", loaded.Email);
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