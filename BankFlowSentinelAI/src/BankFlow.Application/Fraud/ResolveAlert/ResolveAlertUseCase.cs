using BankFlow.Application.Abstractions;
using BankFlow.Application.Abstractions.Accounts;
using BankFlow.Application.Abstractions.Audit;
using BankFlow.Application.Abstractions.Fraud;
using BankFlow.Application.Abstractions.Identity;
using BankFlow.Application.Common;
using BankFlow.Application.Observability;
using BankFlow.Domain.Common;
using BankFlow.Domain.Fraud;
using FluentValidation;

namespace BankFlow.Application.Fraud.ResolveAlert;

public sealed record ResolveAlertRequest(Guid AlertId, bool Approve, string Note);

public sealed class ResolveAlertRequestValidator : AbstractValidator<ResolveAlertRequest>
{
    public ResolveAlertRequestValidator()
    {
        RuleFor(x => x.Note)
            .NotEmpty().WithMessage("Add a note explaining your decision.")
            .MaximumLength(500).WithMessage("Note cannot exceed 500 characters.");
    }
}

/// <summary>Records a human decision on a held payment, and moves the money if it was approved.</summary>
public sealed class ResolveAlertUseCase(
    IFraudAlertRepository alerts,
    IAccountRepository accounts,
    ILedgerRepository ledger,
    ICurrentUser currentUser,
    IAuditLog audit,
    IUnitOfWork unitOfWork,
    BankFlowTelemetry telemetry,
    TimeProvider clock,
    IValidator<ResolveAlertRequest> validator) : IUseCase<ResolveAlertRequest, FraudCaseDto>
{
    public async Task<FraudCaseDto> ExecuteAsync(ResolveAlertRequest request, CancellationToken cancellationToken = default)
    {
        var analyst = currentUser.RequireAnalyst();
        await validator.ValidateAndThrowAsync(request, cancellationToken);

        var found = await alerts.GetCaseAsync(new FraudAlertId(request.AlertId), cancellationToken)
            ?? throw new NotFoundException($"Alert '{request.AlertId}' was not found.");
        var (alert, payment, _, source, _) = found;
        var now = clock.GetUtcNow().UtcDateTime;

        alert.Resolve(request.Approve, analyst, request.Note.Trim(), now);

        if (!request.Approve)
        {
            payment.Reject("Declined after a security review.");
        }
        else
        {
            var destination = await accounts.GetByIdAsync(payment.DestinationAccountId, cancellationToken)
                ?? throw new NotFoundException("The recipient account was not found.");
            try
            {
                await ledger.AddRangeAsync(payment.Execute(source, destination, now), cancellationToken);
            }
            catch (DomainException ex)
            {
                // Balances or statuses can change while a payment waits. The decision still stands;
                // the payment records why it could not go through.
                payment.Fail(ex.Message);
            }
        }

        audit.Record(request.Approve ? "alert.approved" : "alert.rejected", "FraudAlert", alert.Id.ToString(),
            $"{payment.Amount} to {payment.DestinationAccountNumber}; payment {payment.Status.ToString().ToLowerInvariant()}");
        await unitOfWork.SaveChangesAsync(cancellationToken);
        telemetry.FraudDecided(request.Approve);

        return FraudCaseDto.From(found);
    }
}
