using BankFlow.Application.Common;
using BankFlow.Domain.Accounts;
using BankFlow.Domain.Customers;
using BankFlow.Domain.Payments;

namespace BankFlow.Application.Abstractions.Payments;

public interface IPaymentRepository
{
    Task AddAsync(Payment payment, CancellationToken cancellationToken = default);
    Task<Payment?> GetByIdAsync(PaymentId id, CancellationToken cancellationToken = default);
    Task<Payment?> GetByIdempotencyKeyAsync(CustomerId customerId, string key, CancellationToken cancellationToken = default);
    Task<PagedResult<Payment>> ListByCustomerAsync(
        CustomerId customerId, PaymentStatus? status, PageRequest page, CancellationToken cancellationToken = default);

    Task<bool> HasCompletedPaymentAsync(CustomerId customerId, AccountId destination, CancellationToken cancellationToken = default);
    Task<int> CountSinceAsync(CustomerId customerId, DateTime sinceUtc, CancellationToken cancellationToken = default);
}
