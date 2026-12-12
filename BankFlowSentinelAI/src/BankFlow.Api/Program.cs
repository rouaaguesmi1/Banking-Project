using System.Text.Json.Serialization;
using BankFlow.Api;
using BankFlow.Api.Auth;
using BankFlow.Api.Middleware;
using BankFlow.Api.Observability;
using BankFlow.Application;
using BankFlow.Infrastructure;
using BankFlow.Infrastructure.Ai;
using BankFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.AddBankFlowObservability();

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();

var connectionString = builder.Configuration.GetConnectionString("BankFlow")
    ?? throw new InvalidOperationException(
        "Connection string 'BankFlow' was not found. Check appsettings.Development.json.");

builder.Services.AddApplication();
builder.Services.AddInfrastructure(
    connectionString,
    builder.Configuration.GetSection("Ai:Ollama").Get<OllamaOptions>() ?? new OllamaOptions());
builder.AddBankFlowAuthentication();
builder.Services.AddBankFlowRateLimits(builder.Configuration);
builder.Services.AddHealthChecks().AddDbContextCheck<BankFlowDbContext>();

var app = builder.Build();

app.UseMiddleware<RequestLoggingMiddleware>();
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
    app.MapScalarApiReference().AllowAnonymous();
    await PrepareDevelopmentDatabaseAsync(app);
}
else
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

app.MapHealthChecks("/health").AllowAnonymous();
app.MapControllers();

app.Run();

// Migrating at startup is a local convenience. Deployments should run migrations as their own step.
static async Task PrepareDevelopmentDatabaseAsync(WebApplication app)
{
    if (!app.Configuration.GetValue<bool>("Database:MigrateOnStartup")) return;

    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<BankFlowDbContext>().Database.MigrateAsync();

    if (app.Configuration["Database:DemoPassword"] is { Length: > 0 } password)
        await scope.ServiceProvider.GetRequiredService<DemoDataSeeder>().SeedAsync(password);
}

// Exposed so WebApplicationFactory<Program> can bootstrap this app in integration tests.
public partial class Program { }
