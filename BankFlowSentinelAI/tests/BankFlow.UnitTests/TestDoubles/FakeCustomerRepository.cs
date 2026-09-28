using BankFlow.Application.Abstractions.Customers;
using BankFlow.Domain.Customers;

namespace BankFlow.UnitTests.TestDoubles;

public sealed class FakeCustomerRepository : ICustomerRepository
{
    private readonly Dictionary<CustomerId, Customer> _customers = new();

    public Task AddAsync(Customer customer, CancellationToken cancellationToken = default)
    {
        _customers[customer.Id] = customer;
        return Task.CompletedTask;
    }

    public Task<Customer?> GetByIdAsync(CustomerId id, CancellationToken cancellationToken = default)
    {
        _customers.TryGetValue(id, out var customer);
        return Task.FromResult(customer);
    }

    public Task<bool> ExistsWithEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var exists = _customers.Values.Any(c => c.Email.Equals(email, StringComparison.OrdinalIgnoreCase));
        return Task.FromResult(exists);
    }
}