using BankFlow.Api.Middleware;
using BankFlow.Application.Accounts.GetAccountBalance;
using BankFlow.Application.Accounts.OpenAccount;
using BankFlow.Application.Customers.RegisterCustomer;
using BankFlow.Infrastructure;
using FluentValidation;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var connectionString = builder.Configuration.GetConnectionString("BankFlow")
    ?? throw new InvalidOperationException(
        "Connection string 'BankFlow' was not found. Check appsettings.Development.json.");

builder.Services.AddInfrastructure(connectionString);

builder.Services.AddValidatorsFromAssemblyContaining<RegisterCustomerRequestValidator>();

builder.Services.AddScoped<RegisterCustomerUseCase>();
builder.Services.AddScoped<OpenAccountUseCase>();
builder.Services.AddScoped<GetAccountBalanceUseCase>();

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();
app.UseAuthorization();

app.MapControllers();

app.Run();

// Exposed so WebApplicationFactory<Program> can bootstrap this app in integration tests.
public partial class Program { }