using BankFlow.Application.Abstractions.Identity;
using BankFlow.Domain.Customers;
using BankFlow.Domain.Identity;

namespace BankFlow.UnitTests.TestDoubles;

public sealed class FakeCurrentUser : ICurrentUser
{
    public UserId? UserId { get; init; } = new UserId(Guid.NewGuid());
    public string? Email { get; init; } = "someone@example.com";
    public UserRole? Role { get; init; }
    public CustomerId? CustomerId { get; init; }

    public static FakeCurrentUser Customer(CustomerId id) => new() { Role = UserRole.Customer, CustomerId = id };
    public static FakeCurrentUser Analyst() => new() { Role = UserRole.Analyst };
}
