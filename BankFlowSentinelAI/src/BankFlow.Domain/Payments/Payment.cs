using BankFlow.Domain.Accounts;
using BankFlow.Domain.Common;
using BankFlow.Domain.Customers;

namespace BankFlow.Domain.Payments;

public readonly record struct PaymentId(Guid Value)
{
    public static PaymentId New() => new(Guid.NewGuid());
    public override string ToString() => Value.ToString();
}

public enum PaymentStatus
{
    /// <summary>Held by the fraud policy. No money has moved.</summary>
    UnderReview,
    Completed,
    /// <summary>Declined by bank staff. No money has moved.</summary>
    Rejected,
    /// <summary>Approved, but could not be executed (for example, funds were spent meanwhile).</summary>
    Failed
}

public sealed class InvalidPaymentException : DomainException
{
    public InvalidPaymentException(string message) : base(message) { }
}

/// <summary>
/// A transfer between two accounts. A payment starts under review and moves money only in
/// <see cref="Execute"/>, which updates both balances and returns both ledger entries together.
/// </summary>
public class Payment : Entity<PaymentId>
{
    public const int MaxReferenceLength = 140;

    public CustomerId InitiatedBy { get; private set; }
    public AccountId SourceAccountId { get; private set; }
    public AccountId DestinationAccountId { get; private set; }
    public string SourceAccountNumber { get; private set; }
    public string DestinationAccountNumber { get; private set; }
    public Money Amount { get; private set; }
    public string Reference { get; private set; }
    public string IdempotencyKey { get; private set; }
    public PaymentStatus Status { get; private set; }
    public string? StatusReason { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? CompletedAtUtc { get; private set; }

    // Reserved for EF Core materialization — never call directly.
    private Payment()
    {
        SourceAccountNumber = DestinationAccountNumber = Reference = IdempotencyKey = string.Empty;
    }

    private Payment(Account source, Account destination, Money amount, string reference, string idempotencyKey, DateTime nowUtc)
        : base(PaymentId.New())
    {
        InitiatedBy = source.OwnerId;
        SourceAccountId = source.Id;
        DestinationAccountId = destination.Id;
        SourceAccountNumber = source.AccountNumber;
        DestinationAccountNumber = destination.AccountNumber;
        Amount = amount;
        Reference = reference;
        IdempotencyKey = idempotencyKey;
        Status = PaymentStatus.UnderReview;
        CreatedAtUtc = nowUtc;
    }

    public static Payment Create(
        Account source, Account destination, Money amount, string? reference, string idempotencyKey, DateTime nowUtc)
    {
        if (source.Id == destination.Id)
            throw new InvalidPaymentException("Choose two different accounts.");

        EnsureExecutable(source, destination, amount);

        var text = string.IsNullOrWhiteSpace(reference) ? "Transfer" : reference.Trim();
        if (text.Length > MaxReferenceLength)
            throw new InvalidPaymentException($"Reference cannot exceed {MaxReferenceLength} characters.");

        return new Payment(source, destination, amount, text, idempotencyKey, nowUtc);
    }

    /// <summary>Moves the money. Either both legs are applied or an exception leaves both accounts untouched.</summary>
    public IReadOnlyList<LedgerEntry> Execute(Account source, Account destination, DateTime nowUtc)
    {
        EnsureUnderReview();
        if (source.Id != SourceAccountId || destination.Id != DestinationAccountId)
            throw new InvalidPaymentException("These accounts do not belong to this payment.");

        EnsureExecutable(source, destination, Amount);

        source.Debit(Amount);
        destination.Credit(Amount);
        Status = PaymentStatus.Completed;
        CompletedAtUtc = nowUtc;

        var isInternal = source.OwnerId == destination.OwnerId;
        return
        [
            LedgerEntry.ForPayment(source, LedgerDirection.Debit, this, destination.AccountNumber, isInternal, nowUtc),
            LedgerEntry.ForPayment(destination, LedgerDirection.Credit, this, source.AccountNumber, isInternal, nowUtc)
        ];
    }

    public void Reject(string reason) => CloseWith(PaymentStatus.Rejected, reason);

    public void Fail(string reason) => CloseWith(PaymentStatus.Failed, reason);

    private void CloseWith(PaymentStatus status, string reason)
    {
        EnsureUnderReview();
        Status = status;
        StatusReason = reason;
    }

    private void EnsureUnderReview()
    {
        if (Status != PaymentStatus.UnderReview)
            throw new InvalidPaymentException($"This payment is already {Status.ToString().ToLowerInvariant()}.");
    }

    private static void EnsureExecutable(Account source, Account destination, Money amount)
    {
        if (amount.Amount <= 0)
            throw new InvalidMoneyException("Amount must be greater than zero.");
        if (source.Status != AccountStatus.Active)
            throw new AccountNotActiveException(source.Status);
        // Deliberately vague: the payer must not learn the status of someone else's account.
        if (destination.Status != AccountStatus.Active)
            throw new InvalidPaymentException("The recipient account cannot receive payments.");
        if (source.Balance.Currency != destination.Balance.Currency)
            throw new CurrencyMismatchException(source.Balance.Currency, destination.Balance.Currency);
        if (source.Balance < amount)
            throw new InsufficientFundsException(amount, source.Balance);
    }
}
