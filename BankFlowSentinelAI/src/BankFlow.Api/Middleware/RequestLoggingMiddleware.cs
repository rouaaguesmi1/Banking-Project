using System.Diagnostics;
using BankFlow.Api.Auth;

namespace BankFlow.Api.Middleware;

/// <summary>
/// Writes one line per request and returns its trace id in the X-Trace-Id header, so a reported problem
/// can be matched to its logs. Query strings and bodies are left out: they can hold account numbers,
/// passwords, and questions to the assistant.
/// </summary>
public sealed partial class RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
{
    public const string TraceHeader = "X-Trace-Id";

    public static string TraceIdOf(HttpContext context) =>
        Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier;

    public async Task InvokeAsync(HttpContext context)
    {
        if (context.Request.Path == "/health")
        {
            await next(context);
            return;
        }

        var started = Stopwatch.GetTimestamp();
        var traceId = TraceIdOf(context);
        context.Response.Headers[TraceHeader] = traceId;

        await next(context);

        LogRequest(
            context.Response.StatusCode >= 500 ? LogLevel.Error : LogLevel.Information,
            context.Request.Method,
            context.Request.Path,
            context.Response.StatusCode,
            (long)Stopwatch.GetElapsedTime(started).TotalMilliseconds,
            context.User.FindFirst(BankFlowClaims.Subject)?.Value ?? "anonymous",
            traceId);
    }

    [LoggerMessage(Message = "{Method} {Path} returned {StatusCode} in {ElapsedMs} ms for user {UserId} (trace {TraceId})")]
    private partial void LogRequest(
        LogLevel level, string method, string path, int statusCode, long elapsedMs, string userId, string traceId);
}
