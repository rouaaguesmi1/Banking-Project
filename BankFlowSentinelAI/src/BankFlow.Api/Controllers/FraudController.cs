using BankFlow.Api.Auth;
using BankFlow.Application.Ai.AnalyzeAlert;
using BankFlow.Application.Fraud;
using BankFlow.Application.Fraud.ResolveAlert;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace BankFlow.Api.Controllers;

public sealed record ReviewNoteBody(string Note);

[ApiController]
[Route("api/fraud")]
[Authorize(Policies.Analyst)]
public class FraudController(
    ListFraudCasesUseCase listCases,
    GetFraudCaseUseCase getCase,
    GetFraudSummaryUseCase getSummary,
    ResolveAlertUseCase resolveAlert,
    AnalyzeAlertUseCase analyzeAlert) : ControllerBase
{
    [HttpGet("summary")]
    public async Task<IActionResult> Summary(CancellationToken cancellationToken) =>
        Ok(await getSummary.ExecuteAsync(new GetFraudSummaryRequest(), cancellationToken));

    [HttpGet("alerts")]
    public async Task<IActionResult> List(
        CancellationToken cancellationToken,
        [FromQuery] bool open = true, [FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        Ok(await listCases.ExecuteAsync(new ListFraudCasesRequest(open, page, pageSize), cancellationToken));

    [HttpGet("alerts/{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken) =>
        Ok(await getCase.ExecuteAsync(new GetFraudCaseRequest(id), cancellationToken));

    [HttpPost("alerts/{id:guid}/approve")]
    public async Task<IActionResult> Approve(Guid id, [FromBody] ReviewNoteBody body, CancellationToken cancellationToken) =>
        Ok(await resolveAlert.ExecuteAsync(new ResolveAlertRequest(id, Approve: true, body.Note), cancellationToken));

    [HttpPost("alerts/{id:guid}/reject")]
    public async Task<IActionResult> Reject(Guid id, [FromBody] ReviewNoteBody body, CancellationToken cancellationToken) =>
        Ok(await resolveAlert.ExecuteAsync(new ResolveAlertRequest(id, Approve: false, body.Note), cancellationToken));

    /// <summary>Writes an advisory explanation of the alert. It never changes the alert or the payment.</summary>
    [HttpPost("alerts/{id:guid}/analysis")]
    [EnableRateLimiting(RateLimits.Ai)]
    public async Task<IActionResult> Analyze(Guid id, CancellationToken cancellationToken) =>
        Ok(await analyzeAlert.ExecuteAsync(new AnalyzeAlertRequest(id), cancellationToken));
}
