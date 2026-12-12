using BankFlow.Api.Auth;
using BankFlow.Application.Payments.GetPayment;
using BankFlow.Application.Payments.ListPayments;
using BankFlow.Application.Payments.MakePayment;
using BankFlow.Domain.Payments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BankFlow.Api.Controllers;

public sealed record MakePaymentBody(Guid SourceAccountId, string DestinationAccountNumber, decimal Amount, string? Reference);

[ApiController]
[Route("api/payments")]
[Authorize(Policies.Customer)]
public class PaymentsController(
    MakePaymentUseCase makePayment, ListPaymentsUseCase listPayments, GetPaymentUseCase getPayment) : ControllerBase
{
    /// <summary>
    /// Sends a payment. Repeating a request with the same Idempotency-Key returns the original payment
    /// instead of paying twice. The result is either Completed or UnderReview.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Make(
        [FromBody] MakePaymentBody body,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        var result = await makePayment.ExecuteAsync(
            new MakePaymentRequest(
                body.SourceAccountId, body.DestinationAccountNumber, body.Amount, body.Reference, idempotencyKey ?? ""),
            cancellationToken);
        return Created($"/api/payments/{result.Id}", result);
    }

    [HttpGet]
    public async Task<IActionResult> List(
        CancellationToken cancellationToken,
        [FromQuery] PaymentStatus? status = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        Ok(await listPayments.ExecuteAsync(new ListPaymentsRequest(status, page, pageSize), cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken) =>
        Ok(await getPayment.ExecuteAsync(new GetPaymentRequest(id), cancellationToken));
}
