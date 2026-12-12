using System.Net;
using System.Net.Http.Json;
using BankFlow.Api.Controllers;
using BankFlow.Application.Abstractions.Accounts;
using BankFlow.Application.Accounts.Dtos;
using BankFlow.Application.Accounts.LookupRecipient;
using BankFlow.Application.Auth.SignIn;
using BankFlow.Application.Common;
using Microsoft.AspNetCore.Hosting;

namespace BankFlow.IntegrationTests.Api;

public class AccountsApiTests(BankFlowApiFactory factory) : IClassFixture<BankFlowApiFactory>
{
    [Fact]
    public async Task SignUp_OpenAccount_GetBalance_FullFlow_Succeeds()
    {
        var client = await factory.SignUpAsync();

        var account = await client.OpenAccountAsync(500m);

        Assert.Equal(500m, await client.BalanceOfAsync(account));
        var transactions = await client.GetFromJsonAsync<PagedResult<TransactionDto>>(
            $"/api/accounts/{account.Id}/transactions");
        var opening = Assert.Single(transactions!.Items);
        Assert.Equal("Opening deposit", opening.Description);
        Assert.Equal(DateTimeKind.Utc, opening.OccurredAtUtc.Kind);

        var cashFlow = await client.GetFromJsonAsync<List<CashFlowMonth>>("/api/insights/cash-flow?months=3");
        Assert.Equal([0m, 0m, 500m], cashFlow!.Select(m => m.MoneyIn));
    }

    [Theory]
    [InlineData("/api/accounts")]
    [InlineData("/api/payments")]
    [InlineData("/api/fraud/alerts")]
    [InlineData("/api/audit")]
    public async Task Endpoints_WithoutToken_Return401(string path)
    {
        var response = await factory.CreateClient().GetAsync(path);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/fraud/alerts")]
    [InlineData("/api/fraud/summary")]
    [InlineData("/api/audit")]
    public async Task StaffEndpoints_AsCustomer_Return403(string path)
    {
        var client = await factory.SignUpAsync();

        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(path)).StatusCode);
    }

    [Fact]
    public async Task SomeoneElsesAccount_Returns404_ForEveryOperation()
    {
        var owner = await factory.SignUpAsync();
        var stranger = await factory.SignUpAsync("Sam Stranger");
        var account = await owner.OpenAccountAsync(100m);

        foreach (var path in new[] { "", "/balance", "/transactions" })
            Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync($"/api/accounts/{account.Id}{path}")).StatusCode);
        foreach (var action in new[] { "freeze", "activate", "close" })
            Assert.Equal(HttpStatusCode.NotFound,
                (await stranger.PostAsync($"/api/accounts/{account.Id}/{action}", null)).StatusCode);
    }

    [Fact]
    public async Task StaffFreeze_CannotBeLiftedByTheCustomer()
    {
        var customer = await factory.SignUpAsync();
        var analyst = await factory.SignInAnalystAsync();
        var account = await customer.OpenAccountAsync(100m);

        (await analyst.PostAsync($"/api/accounts/{account.Id}/freeze", null)).EnsureSuccessStatusCode();
        var attempt = await customer.PostAsync($"/api/accounts/{account.Id}/activate", null);
        Assert.Equal(HttpStatusCode.BadRequest, attempt.StatusCode);

        (await analyst.PostAsync($"/api/accounts/{account.Id}/activate", null)).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Lookup_ShowsOnlyAPartialName()
    {
        var jane = await factory.SignUpAsync("Jane Alice Doe");
        var sam = await factory.SignUpAsync("Sam Stranger");
        var account = await jane.OpenAccountAsync(0m);

        var recipient = await sam.GetFromJsonAsync<RecipientDto>($"/api/accounts/lookup?accountNumber={account.AccountNumber}");

        Assert.Equal("Jane D.", recipient!.HolderName);
    }

    [Theory]
    [InlineData("JPY", 10)]
    [InlineData("USD", -1)]
    [InlineData("USD", 50_000.01)]
    [InlineData("USD", 1.005)]
    public async Task OpenAccount_WithInvalidInput_Returns400(string currency, decimal balance)
    {
        var client = await factory.SignUpAsync();

        var response = await client.PostAsJsonAsync("/api/accounts", new OpenAccountBody(currency, balance));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithUnknownEmail_Returns401()
    {
        var response = await factory.CreateClient().PostAsJsonAsync(
            "/api/auth/login", new SignInRequest("nobody@example.com", "whatever-123"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_IsRateLimited()
    {
        await using var limited = factory.WithWebHostBuilder(b => b.UseSetting("RateLimits:CredentialsPerMinute", "2"));
        var client = limited.CreateClient();

        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 3; i++)
            statuses.Add((await client.PostAsJsonAsync(
                "/api/auth/login", new SignInRequest("nobody@example.com", "whatever-123"))).StatusCode);

        Assert.Equal([HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.TooManyRequests], statuses);
    }

    [Fact]
    public async Task Health_IsPublicAndChecksTheDatabase()
    {
        Assert.Equal("Healthy", await factory.CreateClient().GetStringAsync("/health"));
    }
}
