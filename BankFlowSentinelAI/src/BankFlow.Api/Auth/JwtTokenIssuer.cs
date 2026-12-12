using System.Security.Claims;
using BankFlow.Application.Abstractions.Identity;
using BankFlow.Domain.Identity;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace BankFlow.Api.Auth;

public static class BankFlowClaims
{
    public const string Subject = "sub";
    public const string Email = "email";
    public const string Role = "role";
    public const string CustomerId = "customer_id";
}

public sealed class JwtTokenIssuer(JwtOptions options, SymmetricSecurityKey signingKey, TimeProvider clock) : ITokenIssuer
{
    public AccessToken Issue(User user)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var expires = now.AddMinutes(options.LifetimeMinutes);

        var claims = new List<Claim>
        {
            new(BankFlowClaims.Subject, user.Id.ToString()),
            new(BankFlowClaims.Email, user.Email),
            new(BankFlowClaims.Role, user.Role.ToString())
        };
        if (user.CustomerId is { } customerId)
            claims.Add(new Claim(BankFlowClaims.CustomerId, customerId.ToString()));

        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = options.Issuer,
            Audience = options.Audience,
            Subject = new ClaimsIdentity(claims),
            IssuedAt = now,
            NotBefore = now,
            Expires = expires,
            SigningCredentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256)
        });

        return new AccessToken(token, expires);
    }
}
