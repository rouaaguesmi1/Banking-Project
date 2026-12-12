using BankFlow.Application.Accounts.OpenAccount;
using BankFlow.Application.Common;
using BankFlow.Domain.Customers;
using BankFlow.UnitTests.TestDoubles;
using FluentValidation;
using Xunit;

namespace BankFlow.UnitTests.Application.Accounts;

public class OpenAccountUseCaseTests
{
    private static async Task<(OpenAccountUseCase UseCase, Customer Customer, FakeUnitOfWork UnitOfWork)> CreateSutAsync()
    {
        var customerRepository = new FakeCustomerRepository();
        var accountRepository = new FakeAccountRepository();
        var unitOfWork = new FakeUnitOfWork();
        var customer = Customer.Create("Jane Doe", "jane@example.com");
        await customerRepository.AddAsync(customer);

        var useCase = new OpenAccountUseCase(
            customerRepository, accountRepository, new FakeLedgerRepository(), new FakeAuditLog(), unitOfWork, new OpenAccountRequestValidator());

        return (useCase, customer, unitOfWork);
    }

    [Fact]
    public async Task ExecuteAsync_WithValidRequest_OpensAccountAndPersists()
    {
        var (useCase, customer, unitOfWork) = await CreateSutAsync();

        var result = await useCase.ExecuteAsync(new OpenAccountRequest(customer.Id.Value, "USD", 100m));

        Assert.Equal(100m, result.Balance);
        Assert.Equal("USD", result.Currency);
        Assert.Equal("Active", result.Status);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task ExecuteAsync_WithUnknownCustomer_ThrowsNotFoundException()
    {
        var (useCase, _, _) = await CreateSutAsync();

        await Assert.ThrowsAsync<NotFoundException>(() =>
            useCase.ExecuteAsync(new OpenAccountRequest(Guid.NewGuid(), "USD", 100m)));
    }

    [Fact]
    public async Task ExecuteAsync_WithNegativeOpeningBalance_ThrowsValidationException()
    {
        var (useCase, customer, _) = await CreateSutAsync();

        await Assert.ThrowsAsync<ValidationException>(() =>
            useCase.ExecuteAsync(new OpenAccountRequest(customer.Id.Value, "USD", -50m)));
    }
}