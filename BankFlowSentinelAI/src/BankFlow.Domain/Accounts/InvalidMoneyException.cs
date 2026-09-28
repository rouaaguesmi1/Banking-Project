using BankFlow.Domain.Common;

namespace BankFlow.Domain.Accounts;

public sealed class InvalidMoneyException : DomainException
{
    public InvalidMoneyException(string message) : base(message) { }
}