using BankFlow.Application.Common;
using BankFlow.Domain.Customers;
using BankFlow.Domain.Identity;

namespace BankFlow.Application.Abstractions.Identity;

/// <summary>The authenticated caller, read from a verified token and never from the request body.</summary>
public interface ICurrentUser
{
    UserId? UserId { get; }
    string? Email { get; }
    UserRole? Role { get; }
    CustomerId? CustomerId { get; }
}

public static class CurrentUserExtensions
{
    public static CustomerId RequireCustomer(this ICurrentUser user) =>
        user.CustomerId ?? throw new AccessDeniedException("Only customers can do this.");

    /// <returns>The analyst's email, for the audit trail.</returns>
    public static string RequireAnalyst(this ICurrentUser user) =>
        user is { Role: UserRole.Analyst, Email: { } email }
            ? email
            : throw new AccessDeniedException("Only bank staff can do this.");
}
