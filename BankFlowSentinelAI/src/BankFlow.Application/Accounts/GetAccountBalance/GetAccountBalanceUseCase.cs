using BankFlow.Application.Abstractions.Accounts;
using BankFlow.Application.Accounts.Dtos;
using BankFlow.Application.Common;
using BankFlow.Domain.Accounts;

namespace BankFlow.Application.Accounts.GetAccountBalance;

public sealed class GetAccountBalanceUseCase : IUseCase<GetAccountBalanceRequest, AccountDto>
{
    private readonly IAccountRepository _accountRepository;

    public GetAccountBalanceUseCase(IAccountRepository accountRepository)
    {
        _accountRepository = accountRepository;
    }

    public async Task<AccountDto> ExecuteAsync(GetAccountBalanceRequest request, CancellationToken cancellationToken = default)
    {
        var accountId = new AccountId(request.AccountId);
        var account = await _accountRepository.GetByIdAsync(accountId, cancellationToken)
            ?? throw new NotFoundException($"Account '{request.AccountId}' was not found.");

        return AccountDto.FromDomain(account);
    }
}