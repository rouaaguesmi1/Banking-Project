using BankFlow.Domain.Accounts;
using BankFlow.Domain.Customers;
using Microsoft.EntityFrameworkCore;

namespace BankFlow.Infrastructure.Persistence;

public class BankFlowDbContext : DbContext
{
    public BankFlowDbContext(DbContextOptions<BankFlowDbContext> options) : base(options) { }

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Account> Accounts => Set<Account>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BankFlowDbContext).Assembly);
    }
}