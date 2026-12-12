using BankFlow.Application.Abstractions;
using BankFlow.Application.Abstractions.Accounts;
using BankFlow.Application.Abstractions.Audit;
using BankFlow.Application.Abstractions.Fraud;
using BankFlow.Application.Abstractions.Identity;
using BankFlow.Application.Abstractions.Payments;
using BankFlow.Application.Accounts;
using BankFlow.Application.Common;
using BankFlow.Application.Observability;
using BankFlow.Domain.Accounts;
using BankFlow.Domain.Fraud;
using BankFlow.Domain.Payments;
using FluentValidation;

namespace BankFlow.Application.Payments.MakePayment;

/// <param name="IdempotencyKey">Chosen by the client once per intended payment, and reused on every retry.</param>
public sealed record MakePaymentRequest(
    Guid SourceAccountId, string DestinationAccountNumber, decimal Amount, string? Reference, string IdempotencyKey);

public sealed class MakePaymentRequestValidator : AbstractValidator<MakePaymentRequest>
{
    public MakePaymentRequestValidator()
    {
        RuleFor(x => x.SourceAccountId).NotEmpty().WithMessage("Choose an account to pay from.");
        RuleFor(x => x.DestinationAccountNumber).NotEmpty().WithMessage("Recipient account number is required.");
        RuleFor(x => x.Amount)
            .GreaterThan(0).WithMessage("Amount must be greater than zero.")
            .PrecisionScale(18, 2, ignoreTrailingZeros: true).WithMessage("Amount can have at most 2 decimals.");
        RuleFor(x => x.Reference)
            .MaximumLength(Payment.MaxReferenceLength)
            .WithMessage($"Reference cannot exceed {Payment.MaxReferenceLength} characters.");
        RuleFor(x => x.IdempotencyKey)
            .NotEmpty().WithMessage("An Idempotency-Key header is required.")
            .MaximumLength(64).WithMessage("Idempotency-Key cannot exceed 64 characters.");
    }
}

/// <summary>
/// Creates a payment, scores it, and either moves the money now or holds it for review. The payment,
/// both balances, both ledger entries, any alert, and the audit record commit in one transaction.
/// </summary>
public sealed class MakePaymentUseCase(
    IAccountRepository accounts,
    IPaymentRepository payments,
    ILedgerRepository ledger,
    IFraudAlertRepository fraudAlerts,
    ICurrentUser currentUser,
    IAuditLog audit,
    IUnitOfWork unitOfWork,
    BankFlowTelemetry telemetry,
    TimeProvider clock,
    IValidator<MakePaymentRequest> validator) : IUseCase<MakePaymentRequest, PaymentDto>
{
    public async Task<PaymentDto> ExecuteAsync(MakePaymentRequest request, CancellationToken cancellationToken = default)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);

        var customerId = currentUser.RequireCustomer();
        var destinationNumber = AccountAccess.NormalizeNumber(request.DestinationAccountNumber);

        var previous = await payments.GetByIdempotencyKeyAsync(customerId, request.IdempotencyKey, cancellationToken);
        if (previous is not null)
        {
            var isSamePayment = previous.SourceAccountId.Value == request.SourceAccountId
                && previous.DestinationAccountNumber == destinationNumber
                && previous.Amount.Amount == request.Amount;
            return isSamePayment
                ? PaymentDto.FromDomain(previous)
                : throw new ConflictException("This Idempotency-Key was already used for a different payment.");
        }

        var source = await accounts.GetOwnedAsync(request.SourceAccountId, currentUser, cancellationToken);
        var destination = await accounts.GetByAccountNumberAsync(destinationNumber, cancellationToken)
            ?? throw new NotFoundException("No BankFlow account has this number.");

        var now = clock.GetUtcNow().UtcDateTime;
        var payment = Payment.Create(
            source, destination, new Money(request.Amount, source.Balance.Currency),
            request.Reference, request.IdempotencyKey, now);

        var assessment = FraudPolicy.Assess(new FraudContext(
            payment.Amount,
            source.Balance,
            IsOwnAccountTransfer: source.OwnerId == destination.OwnerId,
            HasPaidRecipientBefore: await payments.HasCompletedPaymentAsync(customerId, destination.Id, cancellationToken),
            PaymentsInLastTenMinutes: await payments.CountSinceAsync(customerId, now.AddMinutes(-10), cancellationToken),
            SourceAccountAge: now - source.CreatedAtUtc));

        await payments.AddAsync(payment, cancellationToken);

        if (assessment.RequiresReview)
        {
            await fraudAlerts.AddAsync(new FraudAlert(payment, assessment, now), cancellationToken);
            audit.Record("payment.held", "Payment", payment.Id.ToString(),
                $"{payment.Amount} to {destination.AccountNumber}, risk score {assessment.Score}");
        }
        else
        {
            await ledger.AddRangeAsync(payment.Execute(source, destination, now), cancellationToken);
            audit.Record("payment.completed", "Payment", payment.Id.ToString(),
                $"{payment.Amount} to {destination.AccountNumber}, risk score {assessment.Score}");
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        telemetry.PaymentCreated(payment.Status.ToString());
        return PaymentDto.FromDomain(payment);
    }
}
