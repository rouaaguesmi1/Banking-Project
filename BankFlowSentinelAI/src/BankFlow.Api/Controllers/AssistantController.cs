using BankFlow.Api.Auth;
using BankFlow.Application.Ai.AskAssistant;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace BankFlow.Api.Controllers;

[ApiController]
[Route("api/assistant")]
[Authorize(Policies.Customer)]
public class AssistantController(AskAssistantUseCase ask) : ControllerBase
{
    /// <summary>
    /// Answers a question about the signed-in customer's own money, or about how the bank works. It only
    /// looks things up. Each question stands alone: earlier ones are not remembered.
    /// </summary>
    [HttpPost("questions")]
    [EnableRateLimiting(RateLimits.Ai)]
    public async Task<IActionResult> Ask([FromBody] AskAssistantRequest request, CancellationToken cancellationToken) =>
        Ok(await ask.ExecuteAsync(request, cancellationToken));
}
