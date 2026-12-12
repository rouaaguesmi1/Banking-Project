using System.Threading.RateLimiting;
using BankFlow.Api.Auth;

namespace BankFlow.Api;

public static class RateLimits
{
    /// <summary>Sign-in and sign-up, per IP address.</summary>
    public const string Credentials = "credentials";

    /// <summary>Recipient lookups, per user, so account numbers cannot be walked to collect names.</summary>
    public const string Lookup = "lookup";

    /// <summary>AI analysis and assistant questions, per user. Each call occupies the local model for several seconds.</summary>
    public const string Ai = "ai";

    public static IServiceCollection AddBankFlowRateLimits(
        this IServiceCollection services, IConfiguration configuration) =>
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(Credentials, http => PerMinute(http.Connection.RemoteIpAddress?.ToString(),
                configuration.GetValue("RateLimits:CredentialsPerMinute", 15)));
            options.AddPolicy(Lookup, http => PerMinute(UserOf(http), 30));
            options.AddPolicy(Ai, http => PerMinute(UserOf(http), 10));
        });

    private static string? UserOf(HttpContext http) => http.User.FindFirst(BankFlowClaims.Subject)?.Value;

    private static RateLimitPartition<string> PerMinute(string? key, int permits) =>
        RateLimitPartition.GetFixedWindowLimiter(key ?? "unknown", _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permits,
            Window = TimeSpan.FromMinutes(1)
        });
}
