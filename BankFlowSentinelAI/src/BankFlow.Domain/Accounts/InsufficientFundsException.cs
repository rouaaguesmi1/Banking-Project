using BankFlow.Domain.Common;

namespace BankFlow.Domain.Accounts;

public sealed class InsufficientFundsException : DomainException
{
    public InsufficientFundsException(Money requested, Money available)
        : base($"Insufficient funds: {requested} requested, {available} available.") { }
}
