using BankFlow.Api.Auth;
using BankFlow.Application.Insights.GetCashFlow;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BankFlow.Api.Controllers;

[ApiController]
[Route("api/insights")]
[Authorize(Policies.Customer)]
public class InsightsController(GetCashFlowUseCase getCashFlow) : ControllerBase
{
    [HttpGet("cash-flow")]
    public async Task<IActionResult> CashFlow(CancellationToken cancellationToken, [FromQuery] int months = 6) =>
        Ok(await getCashFlow.ExecuteAsync(new GetCashFlowRequest(months), cancellationToken));
}
