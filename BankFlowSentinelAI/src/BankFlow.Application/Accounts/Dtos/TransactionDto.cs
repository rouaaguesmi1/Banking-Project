using BankFlow.Application.Abstractions.Accounts;

namespace BankFlow.Application.Accounts.Dtos;

public sealed record TransactionDto(
    Guid Id,
    Guid AccountId,
    string AccountNumber,
    Guid? PaymentId,
    string Direction,
    decimal Amount,
    string Currency,
    decimal BalanceAfter,
    string Description,
    string? CounterpartyAccountNumber,
    bool IsInternal,
    DateTime OccurredAtUtc)
{
    public static TransactionDto From(LedgerLine line) => new(
        line.Entry.Id.Value,
        line.Entry.AccountId.Value,
        line.AccountNumber,
        line.Entry.PaymentId?.Value,
        line.Entry.Direction.ToString(),
        line.Entry.Amount.Amount,
        line.Entry.Amount.Currency,
        line.Entry.BalanceAfter,
        line.Entry.Description,
        line.Entry.CounterpartyAccountNumber,
        line.Entry.IsInternal,
        line.Entry.OccurredAtUtc);
}
