using System.Net.Http.Headers;
using System.Net.Http.Json;
using BankFlow.Application.Abstractions.Ai;
using BankFlow.Application.Abstractions.Identity;
using BankFlow.Application.Accounts.Dtos;
using BankFlow.Application.Auth;
using BankFlow.Application.Auth.SignIn;
using BankFlow.Application.Auth.SignUp;
using BankFlow.Application.Payments;
using BankFlow.Api.Controllers;
using BankFlow.Domain.Identity;
using BankFlow.Infrastructure.Ai;
using BankFlow.Infrastructure.Persistence;
using BankFlow.IntegrationTests.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace BankFlow.IntegrationTests.Api;

/// <summary>Runs the real API against its own throwaway database, built by the real migrations.</summary>
public sealed class BankFlowApiFactory : WebApplicationFactory<Program>
{
    public const string Password = "correct-horse-9";

    private readonly string _connectionString = TestConnectionStringFactory.CreateUnique();

    public FakeLanguageModel LanguageModel { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // UseSetting, not ConfigureAppConfiguration: Program.cs reads the connection string before the
        // latter is applied, which would point these tests at the development database.
        builder.UseSetting("ConnectionStrings:BankFlow", _connectionString);
        builder.UseSetting("Database:MigrateOnStartup", "true");
        builder.UseSetting("Database:DemoPassword", "");
        builder.UseSetting("RateLimits:CredentialsPerMinute", "1000");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<ILanguageModel>();
            services.AddSingleton<ILanguageModel>(LanguageModel);
            services.RemoveAll<IEmbeddingModel>();
            services.AddSingleton<IEmbeddingModel, NoEmbeddingModel>();
        });
    }

    public async Task<HttpClient> SignUpAsync(string name = "Jane Doe")
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync(
            "/api/auth/register", new SignUpRequest(name, $"{Guid.NewGuid():N}@example.com", Password));
        response.EnsureSuccessStatusCode();
        return WithToken(client, await response.Content.ReadFromJsonAsync<AuthResult>());
    }

    public async Task<HttpClient> SignInAnalystAsync()
    {
        var email = $"{Guid.NewGuid():N}@example.com";
        await using (var scope = Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BankFlowDbContext>();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
            db.Users.Add(User.ForAnalyst(email, "Analyst", hasher.Hash(Password)));
            await db.SaveChangesAsync();
        }

        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new SignInRequest(email, Password));
        response.EnsureSuccessStatusCode();
        return WithToken(client, await response.Content.ReadFromJsonAsync<AuthResult>());
    }

    private static HttpClient WithToken(HttpClient client, AuthResult? auth)
    {
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.Token);
        return client;
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();

        // Refuse to drop anything that is not one of our own test databases.
        if (!new SqlConnectionStringBuilder(_connectionString).InitialCatalog.StartsWith("BankFlowSentinel_Test_")) return;
        var options = new DbContextOptionsBuilder<BankFlowDbContext>().UseSqlServer(_connectionString).Options;
        await using var db = new BankFlowDbContext(options);
        await db.Database.EnsureDeletedAsync();
    }
}

public sealed class FakeLanguageModel : ILanguageModel
{
    /// <summary>Returns a reply for each prompt. A null reply behaves like an unreachable model.</summary>
    public Func<string, string?> Respond { get; set; } = _ => null;

    public string? Reply { set => Respond = _ => value; }

    public Task<LanguageModelReply?> CompleteJsonAsync(
        string systemPrompt, string userPrompt, string jsonSchema, CancellationToken cancellationToken = default) =>
        Task.FromResult(Respond(systemPrompt + userPrompt) is { } reply ? new LanguageModelReply(reply, "fake-model") : null);
}

/// <summary>Keeps tests independent of whether Ollama happens to be running. Help search falls back to words.</summary>
public sealed class NoEmbeddingModel : IEmbeddingModel
{
    public Task<IReadOnlyList<float[]>?> EmbedAsync(
        IReadOnlyList<string> texts, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<float[]>?>(null);
}

internal static class ApiClientExtensions
{
    public static async Task<AccountDto> OpenAccountAsync(this HttpClient client, decimal balance, string currency = "USD")
    {
        var response = await client.PostAsJsonAsync("/api/accounts", new OpenAccountBody(currency, balance));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AccountDto>())!;
    }

    public static async Task<decimal> BalanceOfAsync(this HttpClient client, AccountDto account) =>
        (await client.GetFromJsonAsync<AccountDto>($"/api/accounts/{account.Id}/balance"))!.Balance;

    public static Task<HttpResponseMessage> PayAsync(
        this HttpClient client, AccountDto from, AccountDto to, decimal amount, string? key = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/payments")
        {
            Content = JsonContent.Create(new MakePaymentBody(from.Id, to.AccountNumber, amount, "Test"))
        };
        request.Headers.Add("Idempotency-Key", key ?? Guid.NewGuid().ToString());
        return client.SendAsync(request);
    }

    public static async Task<PaymentDto> ReadPaymentAsync(this HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<PaymentDto>())!;
    }
}
