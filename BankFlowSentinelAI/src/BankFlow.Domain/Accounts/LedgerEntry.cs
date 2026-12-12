using BankFlow.Domain.Common;
using BankFlow.Domain.Payments;

namespace BankFlow.Domain.Accounts;

public readonly record struct LedgerEntryId(Guid Value)
{
    public static LedgerEntryId New() => new(Guid.NewGuid());
    public override string ToString() => Value.ToString();
}

public enum LedgerDirection
{
    Debit,
    Credit
}

/// <summary>
/// One immutable line on an account statement. Every balance change writes exactly one entry,
/// so an account's balance always equals the sum of its credits minus its debits.
/// </summary>
public class LedgerEntry : Entity<LedgerEntryId>
{
    public AccountId AccountId { get; private set; }
    public PaymentId? PaymentId { get; private set; }
    public LedgerDirection Direction { get; private set; }
    public Money Amount { get; private set; }
    public decimal BalanceAfter { get; private set; }
    public string Description { get; private set; }
    public string? CounterpartyAccountNumber { get; private set; }

    /// <summary>Both sides belong to the same customer, so this is not real income or spending.</summary>
    public bool IsInternal { get; private set; }
    public DateTime OccurredAtUtc { get; private set; }

    // Reserved for EF Core materialization — never call directly.
    private LedgerEntry()
    {
        Description = string.Empty;
    }

    private LedgerEntry(
        Account account, LedgerDirection direction, Money amount, string description,
        PaymentId? paymentId, string? counterparty, bool isInternal, DateTime occurredAtUtc)
        : base(LedgerEntryId.New())
    {
        AccountId = account.Id;
        Direction = direction;
        Amount = amount;
        BalanceAfter = account.Balance.Amount;
        Description = description;
        PaymentId = paymentId;
        CounterpartyAccountNumber = counterparty;
        IsInternal = isInternal;
        OccurredAtUtc = occurredAtUtc;
    }

    /// <summary>Records the opening deposit. Call right after <see cref="Account.Open"/>.</summary>
    public static LedgerEntry OpeningDeposit(Account account) =>
        new(account, LedgerDirection.Credit, account.Balance, "Opening deposit", null, null, false, account.CreatedAtUtc);

    /// <summary>Records a payment leg. Call after the account balance has been updated.</summary>
    internal static LedgerEntry ForPayment(
        Account account, LedgerDirection direction, Payment payment, string counterparty, bool isInternal, DateTime nowUtc) =>
        new(account, direction, payment.Amount, payment.Reference, payment.Id, counterparty, isInternal, nowUtc);
}
