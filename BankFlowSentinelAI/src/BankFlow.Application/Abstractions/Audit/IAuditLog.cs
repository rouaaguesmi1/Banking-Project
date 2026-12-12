using BankFlow.Application.Common;
using BankFlow.Domain.Audit;

namespace BankFlow.Application.Abstractions.Audit;

/// <summary>
/// Stages an audit entry in the current unit of work, so the record commits with the change it
/// describes or not at all.
/// </summary>
public interface IAuditLog
{
    /// <param name="actor">Only for callers without a token yet, such as sign-in. Defaults to the current user.</param>
    void Record(string action, string entityType, string entityId, string details, string? actor = null);

    Task<PagedResult<AuditEntry>> ListAsync(string? search, PageRequest page, CancellationToken cancellationToken = default);
}
