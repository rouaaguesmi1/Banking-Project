using System.Net;
using System.Net.Http.Json;
using BankFlow.Application.Accounts.Dtos;
using BankFlow.Application.Accounts.OpenAccount;
using BankFlow.Application.Customers.Dtos;
using BankFlow.Application.Customers.RegisterCustomer;
using BankFlow.Infrastructure.Persistence;
using BankFlow.IntegrationTests.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BankFlow.IntegrationTests.Api;

public class AccountsApiTests : IClassFixture<WebApplicationFactory<Program>>, IAsyncLifetime
{
    private readonly WebApplicationFactory<Program> _baseFactory;
    private WebApplicationFactory<Program> _factory = default!;
    private HttpClient _client = default!;

    public AccountsApiTests(WebApplicationFactory<Program> factory)
    {
        _baseFactory = factory;
    }

    public Task InitializeAsync()
    {
        var connectionString = TestConnectionStringFactory.CreateUnique();

        _factory = _baseFactory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:BankFlow"] = connectionString
                });
            });
        });

        _client = _factory.CreateClient();

        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<BankFlowDbContext>();
        dbContext.Database.EnsureCreated();

        return Task.CompletedTask;
    }

    [Fact]
    public async Task RegisterCustomer_OpenAccount_GetBalance_FullFlow_Succeeds()
    {
        var registerResponse = await _client.PostAsJsonAsync("/api/customers",
            new RegisterCustomerRequest("Jane Doe", "jane.flow@example.com"));
        Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);

        var customer = await registerResponse.Content.ReadFromJsonAsync<CustomerDto>();
        Assert.NotNull(customer);

        var openAccountResponse = await _client.PostAsJsonAsync("/api/accounts",
            new OpenAccountRequest(customer!.Id, "USD", 500m));
        Assert.Equal(HttpStatusCode.Created, openAccountResponse.StatusCode);

        var account = await openAccountResponse.Content.ReadFromJsonAsync<AccountDto>();
        Assert.NotNull(account);

        var balanceResponse = await _client.GetAsync($"/api/accounts/{account!.Id}/balance");
        Assert.Equal(HttpStatusCode.OK, balanceResponse.StatusCode);

        var balance = await balanceResponse.Content.ReadFromJsonAsync<AccountDto>();
        Assert.Equal(500m, balance!.Balance);
    }

    [Fact]
    public async Task OpenAccount_WithUnknownCustomer_Returns404()
    {
        var response = await _client.PostAsJsonAsync("/api/accounts",
            new OpenAccountRequest(Guid.NewGuid(), "USD", 100m));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    public Task DisposeAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<BankFlowDbContext>();
        try { dbContext.Database.EnsureDeleted(); } catch { /* best-effort cleanup */ }

        _client.Dispose();
        _factory.Dispose();
        return Task.CompletedTask;
    }
}