using BankFlow.Application.Abstractions.Identity;
using BankFlow.Domain.Customers;
using BankFlow.Domain.Identity;

namespace BankFlow.Api.Auth;

/// <summary>Reads the caller from the validated token on the current request.</summary>
public sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public UserId? UserId => Guid.TryParse(Find(BankFlowClaims.Subject), out var id) ? new UserId(id) : null;
    public string? Email => Find(BankFlowClaims.Email);
    public UserRole? Role => Enum.TryParse<UserRole>(Find(BankFlowClaims.Role), out var role) ? role : null;
    public CustomerId? CustomerId => Guid.TryParse(Find(BankFlowClaims.CustomerId), out var id) ? new CustomerId(id) : null;

    private string? Find(string claim) => accessor.HttpContext?.User.FindFirst(claim)?.Value;
}
