using BankFlow.Application.Abstractions;
using BankFlow.Application.Abstractions.Accounts;
using BankFlow.Application.Abstractions.Ai;
using BankFlow.Application.Abstractions.Audit;
using BankFlow.Application.Abstractions.Customers;
using BankFlow.Application.Abstractions.Fraud;
using BankFlow.Application.Abstractions.Identity;
using BankFlow.Application.Abstractions.Payments;
using BankFlow.Infrastructure.Ai;
using BankFlow.Infrastructure.Identity;
using BankFlow.Infrastructure.Persistence;
using BankFlow.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BankFlow.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, string connectionString, OllamaOptions ollama)
    {
        services.AddDbContext<BankFlowDbContext>(options =>
            options.UseSqlServer(connectionString));

        services.AddSingleton(TimeProvider.System);

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<ICustomerRepository, CustomerRepository>();
        services.AddScoped<IAccountRepository, AccountRepository>();
        services.AddScoped<ILedgerRepository, LedgerRepository>();
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<IFraudAlertRepository, FraudAlertRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IAuditLog, AuditLog>();
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddScoped<DemoDataSeeder>();

        services.AddSingleton(ollama);
        services.AddHttpClient<ILanguageModel, OllamaLanguageModel>(client =>
        {
            client.BaseAddress = new Uri(ollama.BaseUrl);
            client.Timeout = TimeSpan.FromSeconds(ollama.TimeoutSeconds);
        });

        services.AddHttpClient(OllamaEmbeddingModel.HttpClientName, client =>
        {
            client.BaseAddress = new Uri(ollama.BaseUrl);
            client.Timeout = TimeSpan.FromSeconds(ollama.TimeoutSeconds);
        });
        services.AddSingleton<IEmbeddingModel, OllamaEmbeddingModel>();
        services.AddSingleton<IKnowledgeBase, HelpKnowledgeBase>();

        return services;
    }
}
