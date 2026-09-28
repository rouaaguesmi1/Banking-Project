using BankFlow.Application.Accounts.GetAccountBalance;
using BankFlow.Application.Accounts.OpenAccount;
using Microsoft.AspNetCore.Mvc;

namespace BankFlow.Api.Controllers;

[ApiController]
[Route("api/accounts")]
public class AccountsController : ControllerBase
{
    private readonly OpenAccountUseCase _openAccountUseCase;
    private readonly GetAccountBalanceUseCase _getAccountBalanceUseCase;

    public AccountsController(OpenAccountUseCase openAccountUseCase, GetAccountBalanceUseCase getAccountBalanceUseCase)
    {
        _openAccountUseCase = openAccountUseCase;
        _getAccountBalanceUseCase = getAccountBalanceUseCase;
    }

    [HttpPost]
    public async Task<IActionResult> Open([FromBody] OpenAccountRequest request, CancellationToken cancellationToken)
    {
        var result = await _openAccountUseCase.ExecuteAsync(request, cancellationToken);
        return Created($"/api/accounts/{result.Id}", result);
    }

    [HttpGet("{id:guid}/balance")]
    public async Task<IActionResult> GetBalance(Guid id, CancellationToken cancellationToken)
    {
        var result = await _getAccountBalanceUseCase.ExecuteAsync(new GetAccountBalanceRequest(id), cancellationToken);
        return Ok(result);
    }
}