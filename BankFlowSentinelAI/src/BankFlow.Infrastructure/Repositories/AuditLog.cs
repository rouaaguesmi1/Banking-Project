using BankFlow.Application.Abstractions.Audit;
using BankFlow.Application.Abstractions.Identity;
using BankFlow.Application.Common;
using BankFlow.Domain.Audit;
using BankFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BankFlow.Infrastructure.Repositories;

public class AuditLog(BankFlowDbContext dbContext, ICurrentUser currentUser, TimeProvider clock) : IAuditLog
{
    public void Record(string action, string entityType, string entityId, string details, string? actor = null) =>
        dbContext.AuditEntries.Add(new AuditEntry(
            actor ?? currentUser.Email ?? "system", action, entityType, entityId, details, clock.GetUtcNow().UtcDateTime));

    public Task<PagedResult<AuditEntry>> ListAsync(
        string? search, PageRequest page, CancellationToken cancellationToken = default)
    {
        var entries = dbContext.AuditEntries.AsNoTracking();
        if (!string.IsNullOrEmpty(search))
            entries = entries.Where(e =>
                e.Actor.Contains(search) || e.Action.Contains(search)
                || e.Details.Contains(search) || e.EntityId.Contains(search));

        return entries.OrderByDescending(e => e.Id).ToPageAsync(page, cancellationToken);
    }
}
