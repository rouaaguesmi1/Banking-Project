using BankFlow.Domain.Accounts;

namespace BankFlow.Application.Accounts.Dtos;

public sealed record AccountDto(
    Guid Id,
    Guid OwnerId,
    string AccountNumber,
    string Type,
    decimal Balance,
    string Currency,
    string Status,
    bool FrozenByBank,
    DateTime CreatedAtUtc)
{
    public static AccountDto FromDomain(Account account) => new(
        account.Id.Value,
        account.OwnerId.Value,
        account.AccountNumber,
        account.Type.ToString(),
        account.Balance.Amount,
        account.Balance.Currency,
        account.Status.ToString(),
        account.FrozenByStaff,
        account.CreatedAtUtc);
}
