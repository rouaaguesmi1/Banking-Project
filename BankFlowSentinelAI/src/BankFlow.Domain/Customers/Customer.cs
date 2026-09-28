using BankFlow.Domain.Common;

namespace BankFlow.Domain.Customers;

public class Customer : Entity<CustomerId>
{
    public string FullName { get; private set; }
    public string Email { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    // Reserved for EF Core materialization — never call directly.
    private Customer()
    {
        FullName = string.Empty;
        Email = string.Empty;
    }

    private Customer(CustomerId id, string fullName, string email, DateTime createdAtUtc)
        : base(id)
    {
        FullName = fullName;
        Email = email;
        CreatedAtUtc = createdAtUtc;
    }

    public static Customer Create(string fullName, string email)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            throw new InvalidCustomerDataException("Full name is required.");

        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
            throw new InvalidCustomerDataException("A valid email address is required.");

        return new Customer(
            CustomerId.New(),
            fullName.Trim(),
            email.Trim().ToLowerInvariant(),
            DateTime.UtcNow);
    }
}