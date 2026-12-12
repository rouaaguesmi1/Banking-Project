using BankFlow.Application.Abstractions.Audit;
using BankFlow.Application.Abstractions.Identity;
using BankFlow.Application.Common;
using BankFlow.Domain.Audit;

namespace BankFlow.Application.Audit;

public sealed record ListAuditEntriesRequest(string? Search, int Page, int PageSize);

public sealed record AuditEntryDto(
    long Id, DateTime OccurredAtUtc, string Actor, string Action, string EntityType, string EntityId, string Details)
{
    public static AuditEntryDto FromDomain(AuditEntry e) =>
        new(e.Id, e.OccurredAtUtc, e.Actor, e.Action, e.EntityType, e.EntityId, e.Details);
}

public sealed class ListAuditEntriesUseCase(IAuditLog audit, ICurrentUser currentUser)
    : IUseCase<ListAuditEntriesRequest, PagedResult<AuditEntryDto>>
{
    public async Task<PagedResult<AuditEntryDto>> ExecuteAsync(
        ListAuditEntriesRequest request, CancellationToken cancellationToken = default)
    {
        currentUser.RequireAnalyst();
        var page = await audit.ListAsync(request.Search?.Trim(), new PageRequest(request.Page, request.PageSize), cancellationToken);
        return page.Map(AuditEntryDto.FromDomain);
    }
}
