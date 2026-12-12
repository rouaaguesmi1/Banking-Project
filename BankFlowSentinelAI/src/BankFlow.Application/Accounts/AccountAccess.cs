using BankFlow.Application.Abstractions.Accounts;
using BankFlow.Application.Abstractions.Identity;
using BankFlow.Application.Common;
using BankFlow.Domain.Accounts;

namespace BankFlow.Application.Accounts;

internal static class AccountAccess
{
    /// <summary>
    /// Loads an account only if the current customer owns it. Someone else's account gives the same
    /// "not found" as a missing one, so ids cannot be probed.
    /// </summary>
    public static async Task<Account> GetOwnedAsync(
        this IAccountRepository accounts, Guid id, ICurrentUser currentUser, CancellationToken cancellationToken)
    {
        var customerId = currentUser.RequireCustomer();
        var account = await accounts.GetByIdAsync(new AccountId(id), cancellationToken);

        return account is not null && account.OwnerId == customerId
            ? account
            : throw new NotFoundException($"Account '{id}' was not found.");
    }

    /// <summary>Accepts the spaced format shown on screen, for example "BF 123 456 789".</summary>
    public static string NormalizeNumber(string? value) =>
        (value ?? string.Empty).Replace(" ", string.Empty).ToUpperInvariant();
}
