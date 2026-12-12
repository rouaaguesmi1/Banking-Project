using BankFlow.Application.Abstractions.Accounts;
using BankFlow.Application.Abstractions.Customers;
using BankFlow.Application.Abstractions.Identity;
using BankFlow.Application.Common;

namespace BankFlow.Application.Accounts.LookupRecipient;

public sealed record LookupRecipientRequest(string AccountNumber);

public sealed record RecipientDto(string AccountNumber, string HolderName, string Currency, bool IsOwnAccount);

/// <summary>Confirms who a payment would reach, showing only a partial name to limit what can be harvested.</summary>
public sealed class LookupRecipientUseCase(
    IAccountRepository accounts, ICustomerRepository customers, ICurrentUser currentUser)
    : IUseCase<LookupRecipientRequest, RecipientDto>
{
    private const string NotFoundMessage = "No BankFlow account has this number.";

    public async Task<RecipientDto> ExecuteAsync(LookupRecipientRequest request, CancellationToken cancellationToken = default)
    {
        var customerId = currentUser.RequireCustomer();
        var account = await accounts.GetByAccountNumberAsync(
            AccountAccess.NormalizeNumber(request.AccountNumber), cancellationToken)
            ?? throw new NotFoundException(NotFoundMessage);
        var holder = await customers.GetByIdAsync(account.OwnerId, cancellationToken)
            ?? throw new NotFoundException(NotFoundMessage);

        var isOwn = account.OwnerId == customerId;
        return new RecipientDto(
            account.AccountNumber, isOwn ? holder.FullName : Abbreviate(holder.FullName), account.Balance.Currency, isOwn);
    }

    /// <summary>"Jane Alice Doe" becomes "Jane D."</summary>
    private static string Abbreviate(string fullName)
    {
        var parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length < 2 ? $"{parts[0][0]}." : $"{parts[0]} {parts[^1][0]}.";
    }
}
