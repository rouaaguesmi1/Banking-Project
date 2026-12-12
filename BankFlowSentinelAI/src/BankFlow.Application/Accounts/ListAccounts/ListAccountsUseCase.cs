using BankFlow.Application.Abstractions.Accounts;
using BankFlow.Application.Abstractions.Identity;
using BankFlow.Application.Accounts.Dtos;
using BankFlow.Application.Common;

namespace BankFlow.Application.Accounts.ListAccounts;

public sealed record ListAccountsRequest;

public sealed class ListAccountsUseCase(IAccountRepository accounts, ICurrentUser currentUser)
    : IUseCase<ListAccountsRequest, IReadOnlyList<AccountDto>>
{
    public async Task<IReadOnlyList<AccountDto>> ExecuteAsync(
        ListAccountsRequest request, CancellationToken cancellationToken = default)
    {
        var owned = await accounts.ListByOwnerAsync(currentUser.RequireCustomer(), cancellationToken);
        return [.. owned.Select(AccountDto.FromDomain)];
    }
}
