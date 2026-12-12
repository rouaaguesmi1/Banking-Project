using BankFlow.Application.Abstractions.Audit;
using BankFlow.Application.Common;
using BankFlow.Domain.Audit;

namespace BankFlow.UnitTests.TestDoubles;

public sealed class FakeAuditLog : IAuditLog
{
    public List<string> Actions { get; } = [];

    public void Record(string action, string entityType, string entityId, string details, string? actor = null) =>
        Actions.Add(action);

    public Task<PagedResult<AuditEntry>> ListAsync(
        string? search, PageRequest page, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
}
