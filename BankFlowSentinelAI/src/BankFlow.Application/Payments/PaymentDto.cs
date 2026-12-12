using BankFlow.Domain.Payments;

namespace BankFlow.Application.Payments;

public sealed record PaymentDto(
    Guid Id,
    string SourceAccountNumber,
    string DestinationAccountNumber,
    decimal Amount,
    string Currency,
    string Reference,
    string Status,
    string? StatusReason,
    DateTime CreatedAtUtc,
    DateTime? CompletedAtUtc)
{
    public static PaymentDto FromDomain(Payment payment) => new(
        payment.Id.Value,
        payment.SourceAccountNumber,
        payment.DestinationAccountNumber,
        payment.Amount.Amount,
        payment.Amount.Currency,
        payment.Reference,
        payment.Status.ToString(),
        payment.StatusReason,
        payment.CreatedAtUtc,
        payment.CompletedAtUtc);
}
