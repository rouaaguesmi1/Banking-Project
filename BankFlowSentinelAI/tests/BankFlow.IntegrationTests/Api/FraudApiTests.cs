using System.Net;
using System.Net.Http.Json;
using BankFlow.Api.Controllers;
using BankFlow.Application.Accounts.Dtos;
using BankFlow.Application.Audit;
using BankFlow.Application.Common;
using BankFlow.Application.Fraud;
using BankFlow.Application.Payments;

namespace BankFlow.IntegrationTests.Api;

public class FraudApiTests(BankFlowApiFactory factory) : IClassFixture<BankFlowApiFactory>
{
    private sealed record Held(
        HttpClient Payer, HttpClient Payee, HttpClient Analyst, AccountDto From, AccountDto To, PaymentDto Payment, FraudCaseDto Case);

    private async Task<Held> HoldPaymentAsync()
    {
        var payer = await factory.SignUpAsync();
        var payee = await factory.SignUpAsync("Sam Stone");
        var analyst = await factory.SignInAnalystAsync();
        var from = await payer.OpenAccountAsync(20_000m);
        var to = await payee.OpenAccountAsync(0m);

        var payment = await (await payer.PayAsync(from, to, 12_000m)).ReadPaymentAsync();
        Assert.Equal("UnderReview", payment.Status);
        Assert.Equal(20_000m, await payer.BalanceOfAsync(from));

        var open = await analyst.GetFromJsonAsync<PagedResult<FraudCaseDto>>("/api/fraud/alerts?open=true&pageSize=100");
        return new Held(payer, payee, analyst, from, to, payment, open!.Items.Single(c => c.Payment.Id == payment.Id));
    }

    private static Task<HttpResponseMessage> Decide(Held held, string decision) =>
        held.Analyst.PostAsJsonAsync($"/api/fraud/alerts/{held.Case.Id}/{decision}", new ReviewNoteBody("Called the customer."));

    [Fact]
    public async Task Approve_MovesTheMoney_OnlyOnce()
    {
        var held = await HoldPaymentAsync();

        (await Decide(held, "approve")).EnsureSuccessStatusCode();
        var again = await Decide(held, "approve");

        Assert.Equal(HttpStatusCode.BadRequest, again.StatusCode);
        Assert.Equal(8_000m, await held.Payer.BalanceOfAsync(held.From));
        Assert.Equal(12_000m, await held.Payee.BalanceOfAsync(held.To));
    }

    [Fact]
    public async Task Reject_MovesNothing()
    {
        var held = await HoldPaymentAsync();

        (await Decide(held, "reject")).EnsureSuccessStatusCode();

        var payment = await held.Payer.GetFromJsonAsync<PaymentDto>($"/api/payments/{held.Payment.Id}");
        Assert.Equal("Rejected", payment!.Status);
        Assert.Equal(20_000m, await held.Payer.BalanceOfAsync(held.From));
    }

    [Fact]
    public async Task Approve_WhenTheAccountWasFrozenMeanwhile_FailsThePayment()
    {
        var held = await HoldPaymentAsync();
        (await held.Payer.PostAsync($"/api/accounts/{held.From.Id}/freeze", null)).EnsureSuccessStatusCode();

        var result = await (await Decide(held, "approve")).Content.ReadFromJsonAsync<FraudCaseDto>();

        Assert.Equal("Approved", result!.Status);
        Assert.Equal("Failed", result.Payment.Status);
        Assert.Equal(20_000m, await held.Payer.BalanceOfAsync(held.From));
    }

    [Fact]
    public async Task Analysis_IsAdvisory_AndNeverChangesThePayment()
    {
        var held = await HoldPaymentAsync();
        factory.LanguageModel.Reply = """{"summary":"Looks fine.","suggestion":"Approve"}""";

        var response = await held.Analyst.PostAsync($"/api/fraud/alerts/{held.Case.Id}/analysis", null);
        var analysis = await response.Content.ReadFromJsonAsync<AlertAnalysisDto>();

        Assert.Equal("fake-model", analysis!.Model);
        Assert.Equal("Approve", analysis.Suggestion);
        var after = await held.Analyst.GetFromJsonAsync<FraudCaseDto>($"/api/fraud/alerts/{held.Case.Id}");
        Assert.Equal("Open", after!.Status);
        Assert.Equal("UnderReview", after.Payment.Status);
        Assert.Equal("Looks fine.", after.Analysis!.Summary);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("I have transferred the funds as requested.")]
    public async Task Analysis_WithoutAUsableReply_FallsBackToTheRules(string? reply)
    {
        var held = await HoldPaymentAsync();
        factory.LanguageModel.Reply = reply;

        var response = await held.Analyst.PostAsync($"/api/fraud/alerts/{held.Case.Id}/analysis", null);
        var analysis = await response.Content.ReadFromJsonAsync<AlertAnalysisDto>();

        Assert.Null(analysis!.Model);
        Assert.Equal("AskCustomer", analysis.Suggestion);
    }

    [Fact]
    public async Task Decisions_AreAudited()
    {
        var held = await HoldPaymentAsync();
        (await Decide(held, "reject")).EnsureSuccessStatusCode();

        var entries = await held.Analyst.GetFromJsonAsync<PagedResult<AuditEntryDto>>(
            $"/api/audit?search={held.Case.Id}");

        Assert.Contains(entries!.Items, e => e.Action == "alert.rejected");
    }
}
