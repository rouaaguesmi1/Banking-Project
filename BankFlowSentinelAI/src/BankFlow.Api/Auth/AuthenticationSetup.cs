using BankFlow.Application.Abstractions.Identity;
using BankFlow.Domain.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;

namespace BankFlow.Api.Auth;

public static class Policies
{
    public const string Customer = nameof(UserRole.Customer);
    public const string Analyst = nameof(UserRole.Analyst);
}

public static class AuthenticationSetup
{
    public static void AddBankFlowAuthentication(this WebApplicationBuilder builder)
    {
        var options = builder.Configuration.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();
        var signingKey = options.CreateSigningKey(builder.Environment.IsDevelopment());

        builder.Services.AddSingleton(options);
        builder.Services.AddSingleton(signingKey);
        builder.Services.AddSingleton<ITokenIssuer, JwtTokenIssuer>();
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();

        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(jwt =>
            {
                jwt.MapInboundClaims = false;
                jwt.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = options.Issuer,
                    ValidAudience = options.Audience,
                    IssuerSigningKey = signingKey,
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = BankFlowClaims.Email,
                    RoleClaimType = BankFlowClaims.Role
                };
            });

        // Endpoints require a signed-in user unless they opt out with [AllowAnonymous].
        builder.Services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
            .AddPolicy(Policies.Customer, p => p.RequireRole(nameof(UserRole.Customer)))
            .AddPolicy(Policies.Analyst, p => p.RequireRole(nameof(UserRole.Analyst)));
    }
}
