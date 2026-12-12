using BankFlow.Application.Abstractions.Identity;
using Microsoft.AspNetCore.Identity;

namespace BankFlow.Infrastructure.Identity;

/// <summary>ASP.NET Core Identity's salted PBKDF2 hasher, used without the rest of Identity.</summary>
public sealed class Pbkdf2PasswordHasher : IPasswordHasher
{
    private static readonly object Unused = new();
    private readonly PasswordHasher<object> _hasher = new();

    public string Hash(string password) => _hasher.HashPassword(Unused, password);

    public bool Verify(string hash, string password) =>
        _hasher.VerifyHashedPassword(Unused, hash, password) != PasswordVerificationResult.Failed;
}
