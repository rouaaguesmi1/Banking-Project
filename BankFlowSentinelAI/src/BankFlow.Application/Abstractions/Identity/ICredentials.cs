using BankFlow.Domain.Identity;

namespace BankFlow.Application.Abstractions.Identity;

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string hash, string password);
}

public sealed record AccessToken(string Value, DateTime ExpiresAtUtc);

public interface ITokenIssuer
{
    AccessToken Issue(User user);
}
