using BankFlow.Application.Abstractions;
using BankFlow.Application.Abstractions.Accounts;
using BankFlow.Application.Abstractions.Audit;
using BankFlow.Application.Abstractions.Identity;
using BankFlow.Application.Accounts.Dtos;
using BankFlow.Application.Common;
using BankFlow.Domain.Accounts;
using BankFlow.Domain.Identity;

namespace BankFlow.Application.Accounts.ChangeAccountStatus;

public enum AccountAction
{
    Freeze,
    Activate,
    Close
}

public sealed record ChangeAccountStatusRequest(Guid AccountId, AccountAction Action);

/// <summary>
/// Customers may freeze, unfreeze, and close their own accounts. Staff may freeze and unfreeze any
/// account; a staff freeze cannot be lifted by the customer.
/// </summary>
public sealed class ChangeAccountStatusUseCase(
    IAccountRepository accounts, ICurrentUser currentUser, IAuditLog audit, IUnitOfWork unitOfWork)
    : IUseCase<ChangeAccountStatusRequest, AccountDto>
{
    public async Task<AccountDto> ExecuteAsync(
        ChangeAccountStatusRequest request, CancellationToken cancellationToken = default)
    {
        var byStaff = currentUser.Role == UserRole.Analyst;
        var account = byStaff
            ? await accounts.GetByIdAsync(new AccountId(request.AccountId), cancellationToken)
                ?? throw new NotFoundException($"Account '{request.AccountId}' was not found.")
            : await accounts.GetOwnedAsync(request.AccountId, currentUser, cancellationToken);

        switch (request.Action)
        {
            case AccountAction.Freeze:
                account.Freeze(byStaff);
                break;
            case AccountAction.Activate:
                account.Activate(byStaff);
                break;
            case AccountAction.Close when !byStaff:
                account.Close();
                break;
            default:
                throw new AccessDeniedException("Only the account holder can close an account.");
        }

        audit.Record($"account.{request.Action.ToString().ToLowerInvariant()}", "Account", account.Id.ToString(),
            $"{account.AccountNumber} is now {account.Status.ToString().ToLowerInvariant()}");
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return AccountDto.FromDomain(account);
    }
}
