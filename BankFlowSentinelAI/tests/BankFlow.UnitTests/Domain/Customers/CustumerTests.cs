using BankFlow.Domain.Customers;
using Xunit;

namespace BankFlow.UnitTests.Domain.Customers;

public class CustomerTests
{
    [Fact]
    public void Create_WithValidData_CreatesCustomer()
    {
        var customer = Customer.Create("Jane Doe", "jane@example.com");

        Assert.Equal("Jane Doe", customer.FullName);
        Assert.Equal("jane@example.com", customer.Email);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithInvalidFullName_ThrowsInvalidCustomerDataException(string fullName)
    {
        Assert.Throws<InvalidCustomerDataException>(() => Customer.Create(fullName, "jane@example.com"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-an-email")]
    public void Create_WithInvalidEmail_ThrowsInvalidCustomerDataException(string email)
    {
        Assert.Throws<InvalidCustomerDataException>(() => Customer.Create("Jane Doe", email));
    }
}