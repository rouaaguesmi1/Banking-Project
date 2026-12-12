using System.Collections.Concurrent;
using System.Diagnostics.Metrics;
using System.Text.Json;
using BankFlow.Application.Observability;
using Microsoft.Extensions.DependencyInjection;

namespace BankFlow.IntegrationTests.Api;

public class ObservabilityTests(BankFlowApiFactory factory) : IClassFixture<BankFlowApiFactory>
{
    [Fact]
    public async Task ErrorResponses_CarryTheSameTraceIdAsTheHeader()
    {
        var client = await factory.SignUpAsync();

        var response = await client.GetAsync($"/api/accounts/{Guid.NewGuid()}");

        var header = Assert.Single(response.Headers.GetValues("X-Trace-Id"));
        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(header, body.RootElement.GetProperty("traceId").GetString());
        Assert.Matches("^[0-9a-f]{32}$", header);
    }

    [Fact]
    public async Task Payments_AreCountedOnce_EvenWhenTheRequestIsRepeated()
    {
        var payer = await factory.SignUpAsync();
        var payee = await factory.SignUpAsync("Sam Stone");
        var from = await payer.OpenAccountAsync(20_000m);
        var to = await payee.OpenAccountAsync(0m);

        // Listen only to this test server's meter: other test classes run in the same process.
        var meters = factory.Services.GetRequiredService<IMeterFactory>();
        var statuses = new ConcurrentBag<string?>();
        using var listener = new MeterListener
        {
            InstrumentPublished = (instrument, l) =>
            {
                if (instrument.Meter.Scope == meters && instrument is { Meter.Name: BankFlowTelemetry.Name, Name: "bankflow.payments" })
                    l.EnableMeasurementEvents(instrument);
            }
        };
        listener.SetMeasurementEventCallback<long>((_, _, tags, _) => statuses.Add(tags[0].Value as string));
        listener.Start();

        await payer.PayAsync(from, to, 10m, key: "same-key");
        await payer.PayAsync(from, to, 10m, key: "same-key");
        await payer.PayAsync(from, to, 12_000m);

        Assert.Equal(["Completed", "UnderReview"], statuses.Order());
    }
}
