using BankFlow.Domain.Common;

namespace BankFlow.Domain.Customers;

public sealed class InvalidCustomerDataException : DomainException
{
    public InvalidCustomerDataException(string message) : base(message) { }
}