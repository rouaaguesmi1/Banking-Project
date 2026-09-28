using BankFlow.Domain.Common;

namespace BankFlow.Domain.Accounts;

public sealed class AccountClosureException : DomainException
{
    public AccountClosureException(AccountId accountId, Money remainingBalance)
        : base($"Account {accountId} cannot be closed with a non-zero balance ({remainingBalance}).") { }
}