using BankFlow.Application.Abstractions.Fraud;
using BankFlow.Application.Abstractions.Identity;
using BankFlow.Application.Common;
using BankFlow.Domain.Fraud;

namespace BankFlow.Application.Fraud;

public sealed record ListFraudCasesRequest(bool Open, int Page, int PageSize);

public sealed class ListFraudCasesUseCase(IFraudAlertRepository alerts, ICurrentUser currentUser)
    : IUseCase<ListFraudCasesRequest, PagedResult<FraudCaseDto>>
{
    public async Task<PagedResult<FraudCaseDto>> ExecuteAsync(
        ListFraudCasesRequest request, CancellationToken cancellationToken = default)
    {
        currentUser.RequireAnalyst();
        var page = await alerts.ListCasesAsync(request.Open, new PageRequest(request.Page, request.PageSize), cancellationToken);
        return page.Map(FraudCaseDto.From);
    }
}

public sealed record GetFraudCaseRequest(Guid AlertId);

public sealed class GetFraudCaseUseCase(IFraudAlertRepository alerts, ICurrentUser currentUser)
    : IUseCase<GetFraudCaseRequest, FraudCaseDto>
{
    public async Task<FraudCaseDto> ExecuteAsync(GetFraudCaseRequest request, CancellationToken cancellationToken = default)
    {
        currentUser.RequireAnalyst();
        var found = await alerts.GetCaseAsync(new FraudAlertId(request.AlertId), cancellationToken)
            ?? throw new NotFoundException($"Alert '{request.AlertId}' was not found.");
        return FraudCaseDto.From(found);
    }
}

public sealed record GetFraudSummaryRequest;

public sealed class GetFraudSummaryUseCase(IFraudAlertRepository alerts, ICurrentUser currentUser)
    : IUseCase<GetFraudSummaryRequest, FraudSummary>
{
    public Task<FraudSummary> ExecuteAsync(GetFraudSummaryRequest request, CancellationToken cancellationToken = default)
    {
        currentUser.RequireAnalyst();
        return alerts.GetSummaryAsync(cancellationToken);
    }
}
