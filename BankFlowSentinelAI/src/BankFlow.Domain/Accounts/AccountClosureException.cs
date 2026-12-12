using BankFlow.Domain.Common;

namespace BankFlow.Domain.Accounts;

public sealed class AccountClosureException : DomainException
{
    public AccountClosureException(Money remainingBalance)
        : base($"Move the remaining {remainingBalance} out before closing this account.") { }
}
