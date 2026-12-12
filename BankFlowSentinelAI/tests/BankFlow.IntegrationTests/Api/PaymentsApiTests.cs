using System.Net;
using System.Net.Http.Json;
using BankFlow.Application.Accounts.Dtos;
using BankFlow.Application.Common;
using BankFlow.Application.Payments;

namespace BankFlow.IntegrationTests.Api;

public class PaymentsApiTests(BankFlowApiFactory factory) : IClassFixture<BankFlowApiFactory>
{
    [Fact]
    public async Task Payment_MovesMoneyBetweenCustomers()
    {
        var jane = await factory.SignUpAsync();
        var sam = await factory.SignUpAsync("Sam Stone");
        var from = await jane.OpenAccountAsync(100m);
        var to = await sam.OpenAccountAsync(0m);

        var payment = await (await jane.PayAsync(from, to, 30.25m)).ReadPaymentAsync();

        Assert.Equal("Completed", payment.Status);
        Assert.Equal(69.75m, await jane.BalanceOfAsync(from));
        Assert.Equal(30.25m, await sam.BalanceOfAsync(to));
    }

    [Fact]
    public async Task RepeatedIdempotencyKey_PaysOnce()
    {
        var jane = await factory.SignUpAsync();
        var sam = await factory.SignUpAsync("Sam Stone");
        var from = await jane.OpenAccountAsync(100m);
        var to = await sam.OpenAccountAsync(0m);

        var first = await (await jane.PayAsync(from, to, 10m, "same-key")).ReadPaymentAsync();
        var second = await (await jane.PayAsync(from, to, 10m, "same-key")).ReadPaymentAsync();
        var different = await jane.PayAsync(from, to, 11m, "same-key");

        Assert.Equal(first.Id, second.Id);
        Assert.Equal(HttpStatusCode.Conflict, different.StatusCode);
        Assert.Equal(90m, await jane.BalanceOfAsync(from));
    }

    [Fact]
    public async Task ConcurrentPayments_NeverOverdrawOrLoseMoney()
    {
        var jane = await factory.SignUpAsync();
        var sam = await factory.SignUpAsync("Sam Stone");
        var from = await jane.OpenAccountAsync(100m);
        var to = await sam.OpenAccountAsync(0m);

        var responses = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => jane.PayAsync(from, to, 30m)));

        Assert.All(responses, r => Assert.Contains(
            r.StatusCode, new[] { HttpStatusCode.Created, HttpStatusCode.Conflict, HttpStatusCode.BadRequest }));
        var payments = await jane.GetFromJsonAsync<PagedResult<PaymentDto>>("/api/payments?status=Completed");
        var moved = payments!.TotalCount * 30m;

        Assert.InRange(payments.TotalCount, 1, 3);
        Assert.Equal(100m - moved, await jane.BalanceOfAsync(from));
        Assert.Equal(moved, await sam.BalanceOfAsync(to));
    }

    [Fact]
    public async Task PayingFromSomeoneElsesAccount_Returns404()
    {
        var jane = await factory.SignUpAsync();
        var thief = await factory.SignUpAsync("Theo Thief");
        var victim = await jane.OpenAccountAsync(100m);
        var own = await thief.OpenAccountAsync(0m);

        var response = await thief.PayAsync(victim, own, 50m);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(100m, await jane.BalanceOfAsync(victim));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    [InlineData(0.001)]
    [InlineData(100.01)]
    public async Task InvalidAmounts_Return400(decimal amount)
    {
        var jane = await factory.SignUpAsync();
        var sam = await factory.SignUpAsync("Sam Stone");
        var from = await jane.OpenAccountAsync(100m);
        var to = await sam.OpenAccountAsync(0m);

        Assert.Equal(HttpStatusCode.BadRequest, (await jane.PayAsync(from, to, amount)).StatusCode);
    }

    [Fact]
    public async Task OwnAccountTransfers_AreMarkedInternal()
    {
        var jane = await factory.SignUpAsync();
        var checking = await jane.OpenAccountAsync(1_000m);
        var savings = await jane.OpenAccountAsync(0m);

        await (await jane.PayAsync(checking, savings, 950m)).ReadPaymentAsync();

        var all = await jane.GetFromJsonAsync<PagedResult<TransactionDto>>("/api/transactions");
        Assert.Equal(2, all!.Items.Count(t => t.IsInternal));
        Assert.Equal(3, all.TotalCount);
    }
}
