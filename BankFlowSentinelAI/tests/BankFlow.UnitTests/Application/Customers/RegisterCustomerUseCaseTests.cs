using BankFlow.Application.Common;
using BankFlow.Application.Customers.RegisterCustomer;
using BankFlow.UnitTests.TestDoubles;
using FluentValidation;
using Xunit;

namespace BankFlow.UnitTests.Application.Customers;

public class RegisterCustomerUseCaseTests
{
    private static RegisterCustomerUseCase CreateUseCase(
        FakeCustomerRepository repository, FakeUnitOfWork unitOfWork) =>
        new(repository, unitOfWork, new RegisterCustomerRequestValidator());

    [Fact]
    public async Task ExecuteAsync_WithValidRequest_CreatesCustomerAndPersists()
    {
        var repository = new FakeCustomerRepository();
        var unitOfWork = new FakeUnitOfWork();
        var useCase = CreateUseCase(repository, unitOfWork);

        var result = await useCase.ExecuteAsync(new RegisterCustomerRequest("Jane Doe", "jane@example.com"));

        Assert.Equal("Jane Doe", result.FullName);
        Assert.Equal("jane@example.com", result.Email);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task ExecuteAsync_WithDuplicateEmail_ThrowsConflictException()
    {
        var repository = new FakeCustomerRepository();
        var unitOfWork = new FakeUnitOfWork();
        var useCase = CreateUseCase(repository, unitOfWork);

        await useCase.ExecuteAsync(new RegisterCustomerRequest("Jane Doe", "jane@example.com"));

        await Assert.ThrowsAsync<ConflictException>(() =>
            useCase.ExecuteAsync(new RegisterCustomerRequest("Jane Two", "jane@example.com")));
    }

    [Fact]
    public async Task ExecuteAsync_WithInvalidEmail_ThrowsValidationException()
    {
        var repository = new FakeCustomerRepository();
        var unitOfWork = new FakeUnitOfWork();
        var useCase = CreateUseCase(repository, unitOfWork);

        await Assert.ThrowsAsync<ValidationException>(() =>
            useCase.ExecuteAsync(new RegisterCustomerRequest("Jane Doe", "not-an-email")));
    }
}