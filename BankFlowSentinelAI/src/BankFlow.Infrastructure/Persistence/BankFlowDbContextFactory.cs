using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace BankFlow.Infrastructure.Persistence;

/// <summary>
/// Used only by EF Core tooling (`dotnet ef migrations add`, `dotnet ef database update`)
/// to construct a DbContext at design time. Never used at runtime — the Api composes
/// the real DbContextOptions via DI (see DependencyInjection.cs).
/// </summary>
public class BankFlowDbContextFactory : IDesignTimeDbContextFactory<BankFlowDbContext>
{
    public BankFlowDbContext CreateDbContext(string[] args)
    {
        // Adjust this fallback to match your local SQL Server instance,
        // or set the BANKFLOW_DESIGNTIME_CONNECTION environment variable instead.
        var connectionString = Environment.GetEnvironmentVariable("BANKFLOW_DESIGNTIME_CONNECTION")
    ?? "Server=localhost\\SQLEXPRESS;Database=BankFlowSentinel;Trusted_Connection=True;TrustServerCertificate=True;";

        var optionsBuilder = new DbContextOptionsBuilder<BankFlowDbContext>();
        optionsBuilder.UseSqlServer(connectionString);

        return new BankFlowDbContext(optionsBuilder.Options);
    }
}