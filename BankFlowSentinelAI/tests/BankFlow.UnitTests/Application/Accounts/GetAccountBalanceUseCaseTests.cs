using BankFlow.Application.Accounts.GetAccountBalance;
using BankFlow.Application.Common;
using BankFlow.Domain.Accounts;
using BankFlow.Domain.Customers;
using BankFlow.UnitTests.TestDoubles;
using Xunit;

namespace BankFlow.UnitTests.Application.Accounts;

public class GetAccountBalanceUseCaseTests
{
    [Fact]
    public async Task ExecuteAsync_WithExistingAccount_ReturnsBalance()
    {
        var accountRepository = new FakeAccountRepository();
        var account = Account.Open(CustomerId.New(), "USD", 250m);
        await accountRepository.AddAsync(account);

        var useCase = new GetAccountBalanceUseCase(accountRepository);

        var result = await useCase.ExecuteAsync(new GetAccountBalanceRequest(account.Id.Value));

        Assert.Equal(250m, result.Balance);
        Assert.Equal("USD", result.Currency);
    }

    [Fact]
    public async Task ExecuteAsync_WithUnknownAccount_ThrowsNotFoundException()
    {
        var accountRepository = new FakeAccountRepository();
        var useCase = new GetAccountBalanceUseCase(accountRepository);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            useCase.ExecuteAsync(new GetAccountBalanceRequest(Guid.NewGuid())));
    }
}