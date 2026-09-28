using BankFlow.Domain.Customers;

namespace BankFlow.Application.Customers.Dtos;

public sealed record CustomerDto(Guid Id, string FullName, string Email, DateTime CreatedAtUtc)
{
    public static CustomerDto FromDomain(Customer customer) => new(
        customer.Id.Value,
        customer.FullName,
        customer.Email,
        customer.CreatedAtUtc);
}