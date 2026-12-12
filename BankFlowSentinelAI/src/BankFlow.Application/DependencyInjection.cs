using BankFlow.Application.Ai.AskAssistant;
using BankFlow.Application.Common;
using BankFlow.Application.Observability;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace BankFlow.Application;

public static class DependencyInjection
{
    /// <summary>Registers every use case, validator, and assistant tool in this assembly.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;

        services.AddValidatorsFromAssembly(assembly);

        var useCases = assembly.GetTypes().Where(t =>
            t is { IsClass: true, IsAbstract: false }
            && t.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IUseCase<,>)));
        foreach (var useCase in useCases)
            services.AddScoped(useCase);

        var tools = assembly.GetTypes().Where(t =>
            t is { IsClass: true, IsAbstract: false } && t.IsAssignableTo(typeof(IAssistantTool)));
        foreach (var tool in tools)
            services.AddScoped(typeof(IAssistantTool), tool);

        services.AddMetrics();
        services.AddSingleton<BankFlowTelemetry>();

        return services;
    }
}
