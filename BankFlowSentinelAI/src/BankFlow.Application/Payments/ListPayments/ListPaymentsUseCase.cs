using BankFlow.Application.Abstractions.Identity;
using BankFlow.Application.Abstractions.Payments;
using BankFlow.Application.Common;
using BankFlow.Domain.Payments;

namespace BankFlow.Application.Payments.ListPayments;

public sealed record ListPaymentsRequest(PaymentStatus? Status, int Page, int PageSize);

public sealed class ListPaymentsUseCase(IPaymentRepository payments, ICurrentUser currentUser)
    : IUseCase<ListPaymentsRequest, PagedResult<PaymentDto>>
{
    public async Task<PagedResult<PaymentDto>> ExecuteAsync(
        ListPaymentsRequest request, CancellationToken cancellationToken = default)
    {
        var page = await payments.ListByCustomerAsync(
            currentUser.RequireCustomer(), request.Status, new PageRequest(request.Page, request.PageSize), cancellationToken);
        return page.Map(PaymentDto.FromDomain);
    }
}
