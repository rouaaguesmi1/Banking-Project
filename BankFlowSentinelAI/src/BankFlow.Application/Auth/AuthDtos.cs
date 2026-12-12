using BankFlow.Domain.Identity;

namespace BankFlow.Application.Auth;

public sealed record UserDto(Guid Id, string Email, string DisplayName, string Role, Guid? CustomerId)
{
    public static UserDto FromDomain(User user) =>
        new(user.Id.Value, user.Email, user.DisplayName, user.Role.ToString(), user.CustomerId?.Value);
}

public sealed record AuthResult(string Token, DateTime ExpiresAtUtc, UserDto User);
