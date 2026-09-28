using BankFlow.Domain.Common;

namespace BankFlow.Domain.Accounts;

public sealed class AccountNotActiveException : DomainException
{
    public AccountNotActiveException(AccountId accountId, AccountStatus currentStatus)
        : base($"Account {accountId} is not active (current status: {currentStatus}).") { }
}