using BankFlow.Api.Auth;
using BankFlow.Application.Audit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BankFlow.Api.Controllers;

[ApiController]
[Route("api/audit")]
[Authorize(Policies.Analyst)]
public class AuditController(ListAuditEntriesUseCase listEntries) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        CancellationToken cancellationToken,
        [FromQuery] string? search = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 25) =>
        Ok(await listEntries.ExecuteAsync(new ListAuditEntriesRequest(search, page, pageSize), cancellationToken));
}
