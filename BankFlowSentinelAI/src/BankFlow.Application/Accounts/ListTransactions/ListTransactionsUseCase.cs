using BankFlow.Application.Abstractions.Accounts;
using BankFlow.Application.Abstractions.Identity;
using BankFlow.Application.Accounts.Dtos;
using BankFlow.Application.Common;
using BankFlow.Domain.Accounts;

namespace BankFlow.Application.Accounts.ListTransactions;

/// <param name="AccountId">Null lists transactions across all of the customer's accounts.</param>
public sealed record ListTransactionsRequest(Guid? AccountId, int Page, int PageSize);

public sealed class ListTransactionsUseCase(
    IAccountRepository accounts, ILedgerRepository ledger, ICurrentUser currentUser)
    : IUseCase<ListTransactionsRequest, PagedResult<TransactionDto>>
{
    public async Task<PagedResult<TransactionDto>> ExecuteAsync(
        ListTransactionsRequest request, CancellationToken cancellationToken = default)
    {
        AccountId? accountId = null;
        if (request.AccountId is { } id)
            accountId = (await accounts.GetOwnedAsync(id, currentUser, cancellationToken)).Id;

        var lines = await ledger.ListAsync(
            currentUser.RequireCustomer(), accountId, new PageRequest(request.Page, request.PageSize), cancellationToken);

        return lines.Map(TransactionDto.From);
    }
}
