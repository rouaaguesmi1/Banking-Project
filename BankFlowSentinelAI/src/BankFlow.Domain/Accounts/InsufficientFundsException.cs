using BankFlow.Domain.Common;

namespace BankFlow.Domain.Accounts;

public sealed class InsufficientFundsException : DomainException
{
    public InsufficientFundsException(AccountId accountId, Money requested, Money available)
        : base($"Account {accountId} has insufficient funds. Requested {requested}, available {available}.") { }
}