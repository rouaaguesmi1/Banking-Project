using BankFlow.Application.Abstractions.Accounts;
using BankFlow.Application.Abstractions.Identity;
using BankFlow.Application.Accounts.Dtos;
using BankFlow.Application.Common;

namespace BankFlow.Application.Accounts.GetAccountBalance;

public sealed class GetAccountBalanceUseCase(IAccountRepository accounts, ICurrentUser currentUser)
    : IUseCase<GetAccountBalanceRequest, AccountDto>
{
    public async Task<AccountDto> ExecuteAsync(GetAccountBalanceRequest request, CancellationToken cancellationToken = default)
    {
        var account = await accounts.GetOwnedAsync(request.AccountId, currentUser, cancellationToken);
        return AccountDto.FromDomain(account);
    }
}
