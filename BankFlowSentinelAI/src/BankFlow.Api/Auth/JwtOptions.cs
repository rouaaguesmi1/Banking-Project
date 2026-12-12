using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace BankFlow.Api.Auth;

public sealed class JwtOptions
{
    public const int MinimumKeyBytes = 32;

    public string Issuer { get; set; } = "bankflow";
    public string Audience { get; set; } = "bankflow-web";
    public int LifetimeMinutes { get; set; } = 60;

    /// <summary>Signing key. Supply it through an environment variable or user secrets, never appsettings.</summary>
    public string? Key { get; set; }

    /// <summary>
    /// Development runs without a configured key get a random one, so no secret sits in the
    /// repository. The cost is that restarting the API signs everyone out.
    /// </summary>
    public SymmetricSecurityKey CreateSigningKey(bool isDevelopment)
    {
        if (string.IsNullOrWhiteSpace(Key))
            return isDevelopment
                ? new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(MinimumKeyBytes))
                : throw new InvalidOperationException("Set Jwt__Key to a random value of at least 32 bytes.");

        var bytes = Encoding.UTF8.GetBytes(Key);
        return bytes.Length >= MinimumKeyBytes
            ? new SymmetricSecurityKey(bytes)
            : throw new InvalidOperationException("Jwt__Key must be at least 32 bytes long.");
    }
}
