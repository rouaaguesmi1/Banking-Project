using BankFlow.Application.Abstractions.Payments;
using BankFlow.Application.Common;
using BankFlow.Domain.Accounts;
using BankFlow.Domain.Customers;
using BankFlow.Domain.Payments;
using BankFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BankFlow.Infrastructure.Repositories;

public class PaymentRepository(BankFlowDbContext dbContext) : IPaymentRepository
{
    public async Task AddAsync(Payment payment, CancellationToken cancellationToken = default) =>
        await dbContext.Payments.AddAsync(payment, cancellationToken);

    public Task<Payment?> GetByIdAsync(PaymentId id, CancellationToken cancellationToken = default) =>
        dbContext.Payments.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public Task<Payment?> GetByIdempotencyKeyAsync(
        CustomerId customerId, string key, CancellationToken cancellationToken = default) =>
        dbContext.Payments.FirstOrDefaultAsync(
            p => p.InitiatedBy == customerId && p.IdempotencyKey == key, cancellationToken);

    public Task<PagedResult<Payment>> ListByCustomerAsync(
        CustomerId customerId, PaymentStatus? status, PageRequest page, CancellationToken cancellationToken = default) =>
        dbContext.Payments.AsNoTracking()
            .Where(p => p.InitiatedBy == customerId && (status == null || p.Status == status))
            .OrderByDescending(p => p.CreatedAtUtc).ThenBy(p => p.Id)
            .ToPageAsync(page, cancellationToken);

    public Task<bool> HasCompletedPaymentAsync(
        CustomerId customerId, AccountId destination, CancellationToken cancellationToken = default) =>
        dbContext.Payments.AnyAsync(
            p => p.InitiatedBy == customerId && p.DestinationAccountId == destination && p.Status == PaymentStatus.Completed,
            cancellationToken);

    public Task<int> CountSinceAsync(CustomerId customerId, DateTime sinceUtc, CancellationToken cancellationToken = default) =>
        dbContext.Payments.CountAsync(p => p.InitiatedBy == customerId && p.CreatedAtUtc >= sinceUtc, cancellationToken);
}
