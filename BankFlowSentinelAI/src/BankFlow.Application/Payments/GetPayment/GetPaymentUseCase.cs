using BankFlow.Application.Abstractions.Identity;
using BankFlow.Application.Abstractions.Payments;
using BankFlow.Application.Common;
using BankFlow.Domain.Payments;

namespace BankFlow.Application.Payments.GetPayment;

public sealed record GetPaymentRequest(Guid PaymentId);

public sealed class GetPaymentUseCase(IPaymentRepository payments, ICurrentUser currentUser)
    : IUseCase<GetPaymentRequest, PaymentDto>
{
    public async Task<PaymentDto> ExecuteAsync(GetPaymentRequest request, CancellationToken cancellationToken = default)
    {
        var customerId = currentUser.RequireCustomer();
        var payment = await payments.GetByIdAsync(new PaymentId(request.PaymentId), cancellationToken);

        return payment is not null && payment.InitiatedBy == customerId
            ? PaymentDto.FromDomain(payment)
            : throw new NotFoundException($"Payment '{request.PaymentId}' was not found.");
    }
}
