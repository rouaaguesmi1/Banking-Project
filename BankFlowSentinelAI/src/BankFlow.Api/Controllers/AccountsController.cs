using BankFlow.Api.Auth;
using BankFlow.Application.Abstractions.Identity;
using BankFlow.Application.Accounts.ChangeAccountStatus;
using BankFlow.Application.Accounts.GetAccountBalance;
using BankFlow.Application.Accounts.ListAccounts;
using BankFlow.Application.Accounts.ListTransactions;
using BankFlow.Application.Accounts.LookupRecipient;
using BankFlow.Application.Accounts.OpenAccount;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace BankFlow.Api.Controllers;

/// <param name="OpeningBalance">Simulated money, capped at 50,000.</param>
public sealed record OpenAccountBody(string Currency, decimal OpeningBalance, string Type = "Checking");

[ApiController]
[Route("api/accounts")]
public class AccountsController(
    ICurrentUser currentUser,
    OpenAccountUseCase openAccount,
    ListAccountsUseCase listAccounts,
    GetAccountBalanceUseCase getAccountBalance,
    ListTransactionsUseCase listTransactions,
    ChangeAccountStatusUseCase changeStatus,
    LookupRecipientUseCase lookupRecipient) : ControllerBase
{
    /// <summary>Opens an account for the signed-in customer. The owner never comes from the request.</summary>
    [HttpPost]
    [Authorize(Policies.Customer)]
    public async Task<IActionResult> Open([FromBody] OpenAccountBody body, CancellationToken cancellationToken)
    {
        var request = new OpenAccountRequest(
            currentUser.RequireCustomer().Value, body.Currency, body.OpeningBalance, body.Type);
        var result = await openAccount.ExecuteAsync(request, cancellationToken);
        return Created($"/api/accounts/{result.Id}", result);
    }

    [HttpGet]
    [Authorize(Policies.Customer)]
    public async Task<IActionResult> List(CancellationToken cancellationToken) =>
        Ok(await listAccounts.ExecuteAsync(new ListAccountsRequest(), cancellationToken));

    [HttpGet("{id:guid}")]
    [HttpGet("{id:guid}/balance")]
    [Authorize(Policies.Customer)]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken) =>
        Ok(await getAccountBalance.ExecuteAsync(new GetAccountBalanceRequest(id), cancellationToken));

    [HttpGet("{id:guid}/transactions")]
    [Authorize(Policies.Customer)]
    public async Task<IActionResult> Transactions(
        Guid id, CancellationToken cancellationToken, [FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        Ok(await listTransactions.ExecuteAsync(new ListTransactionsRequest(id, page, pageSize), cancellationToken));

    [HttpGet("/api/transactions")]
    [Authorize(Policies.Customer)]
    public async Task<IActionResult> AllTransactions(
        CancellationToken cancellationToken, [FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        Ok(await listTransactions.ExecuteAsync(new ListTransactionsRequest(null, page, pageSize), cancellationToken));

    [HttpGet("lookup")]
    [Authorize(Policies.Customer)]
    [EnableRateLimiting(RateLimits.Lookup)]
    public async Task<IActionResult> Lookup([FromQuery] string accountNumber, CancellationToken cancellationToken) =>
        Ok(await lookupRecipient.ExecuteAsync(new LookupRecipientRequest(accountNumber), cancellationToken));

    // Open to both roles: the use case decides what each may do, and to which accounts.
    [HttpPost("{id:guid}/freeze")]
    public Task<IActionResult> Freeze(Guid id, CancellationToken cancellationToken) =>
        ChangeStatus(id, AccountAction.Freeze, cancellationToken);

    [HttpPost("{id:guid}/activate")]
    public Task<IActionResult> Activate(Guid id, CancellationToken cancellationToken) =>
        ChangeStatus(id, AccountAction.Activate, cancellationToken);

    [HttpPost("{id:guid}/close")]
    public Task<IActionResult> Close(Guid id, CancellationToken cancellationToken) =>
        ChangeStatus(id, AccountAction.Close, cancellationToken);

    private async Task<IActionResult> ChangeStatus(Guid id, AccountAction action, CancellationToken cancellationToken) =>
        Ok(await changeStatus.ExecuteAsync(new ChangeAccountStatusRequest(id, action), cancellationToken));
}
