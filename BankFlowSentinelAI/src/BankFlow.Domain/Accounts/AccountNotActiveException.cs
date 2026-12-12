using BankFlow.Domain.Common;

namespace BankFlow.Domain.Accounts;

public sealed class AccountNotActiveException : DomainException
{
    public AccountNotActiveException(AccountStatus currentStatus)
        : base($"This account is {currentStatus.ToString().ToLowerInvariant()} and cannot be used for this operation.") { }
}
