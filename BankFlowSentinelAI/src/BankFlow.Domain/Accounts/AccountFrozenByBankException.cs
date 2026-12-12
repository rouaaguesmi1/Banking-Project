using BankFlow.Domain.Common;

namespace BankFlow.Domain.Accounts;

public sealed class AccountFrozenByBankException : DomainException
{
    public AccountFrozenByBankException()
        : base("The bank froze this account. Only bank staff can change it.") { }
}
