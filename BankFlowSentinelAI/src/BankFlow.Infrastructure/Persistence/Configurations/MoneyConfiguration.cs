using BankFlow.Domain.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BankFlow.Infrastructure.Persistence.Configurations;

internal static class MoneyConfiguration
{
    /// <summary>Maps Money to two columns: {prefix}Amount and {prefix}Currency.</summary>
    public static void ConfigureMoney(this ComplexPropertyBuilder<Money> money, string prefix)
    {
        money.Property(m => m.Amount).HasColumnName($"{prefix}Amount").HasPrecision(18, 2).IsRequired();
        money.Property(m => m.Currency).HasColumnName($"{prefix}Currency").HasMaxLength(3).IsRequired();
    }
}
