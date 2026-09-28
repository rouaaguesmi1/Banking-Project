using BankFlow.Domain.Common;

namespace BankFlow.Domain.Accounts;

public sealed class CurrencyMismatchException : DomainException
{
    public CurrencyMismatchException(string expectedCurrency, string actualCurrency)
        : base($"Currency mismatch: expected '{expectedCurrency}' but got '{actualCurrency}'.") { }
}