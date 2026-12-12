using BankFlow.Application.Observability;
using OpenTelemetry;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace BankFlow.Api.Observability;

public static class ObservabilitySetup
{
    /// <summary>
    /// Collects traces, metrics, and logs. They leave this process only when the standard
    /// OTEL_EXPORTER_OTLP_ENDPOINT setting names a collector, such as the dashboard in compose.yaml.
    /// </summary>
    public static void AddBankFlowObservability(this WebApplicationBuilder builder)
    {
        // Machines read production logs, so write one JSON object per line. Development keeps readable text.
        if (!builder.Environment.IsDevelopment())
            builder.Logging.ClearProviders().AddJsonConsole(o => o.IncludeScopes = true);

        var telemetry = builder.Services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService("bankflow-api"))
            .WithTracing(tracing => tracing
                .AddSource(BankFlowTelemetry.Name)
                .AddAspNetCoreInstrumentation(o => o.Filter = http => http.Request.Path != "/health")
                .AddHttpClientInstrumentation()
                .AddSqlClientInstrumentation())
            .WithMetrics(metrics => metrics
                .AddMeter(BankFlowTelemetry.Name)
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation())
            .WithLogging();

        if (!string.IsNullOrWhiteSpace(builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]))
            telemetry.UseOtlpExporter();
    }
}
