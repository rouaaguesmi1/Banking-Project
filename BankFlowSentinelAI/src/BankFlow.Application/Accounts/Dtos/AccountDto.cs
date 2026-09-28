using BankFlow.Domain.Accounts;

namespace BankFlow.Application.Accounts.Dtos;

public sealed record AccountDto(
    Guid Id,
    Guid OwnerId,
    string AccountNumber,
    decimal Balance,
    string Currency,
    string Status,
    DateTime CreatedAtUtc)
{
    public static AccountDto FromDomain(Account account) => new(
        account.Id.Value,
        account.OwnerId.Value,
        account.AccountNumber,
        account.Balance.Amount,
        account.Balance.Currency,
        account.Status.ToString(),
        account.CreatedAtUtc);
}