using BankFlow.Application.Abstractions;
using BankFlow.Application.Abstractions.Accounts;
using BankFlow.Application.Abstractions.Audit;
using BankFlow.Application.Abstractions.Customers;
using BankFlow.Application.Accounts.Dtos;
using BankFlow.Application.Common;
using BankFlow.Domain.Accounts;
using BankFlow.Domain.Customers;
using FluentValidation;

namespace BankFlow.Application.Accounts.OpenAccount;

public sealed class OpenAccountUseCase : IUseCase<OpenAccountRequest, AccountDto>
{
    public const int MaxAccountsPerCustomer = 10;

    private readonly ICustomerRepository _customerRepository;
    private readonly IAccountRepository _accountRepository;
    private readonly ILedgerRepository _ledgerRepository;
    private readonly IAuditLog _auditLog;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<OpenAccountRequest> _validator;

    public OpenAccountUseCase(
        ICustomerRepository customerRepository,
        IAccountRepository accountRepository,
        ILedgerRepository ledgerRepository,
        IAuditLog auditLog,
        IUnitOfWork unitOfWork,
        IValidator<OpenAccountRequest> validator)
    {
        _customerRepository = customerRepository;
        _accountRepository = accountRepository;
        _ledgerRepository = ledgerRepository;
        _auditLog = auditLog;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<AccountDto> ExecuteAsync(OpenAccountRequest request, CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(request, cancellationToken);

        var customerId = new CustomerId(request.CustomerId);
        var customer = await _customerRepository.GetByIdAsync(customerId, cancellationToken)
            ?? throw new NotFoundException($"Customer '{request.CustomerId}' was not found.");

        var existing = await _accountRepository.ListByOwnerAsync(customerId, cancellationToken);
        if (existing.Count(a => a.Status != AccountStatus.Closed) >= MaxAccountsPerCustomer)
            throw new ConflictException($"You can have up to {MaxAccountsPerCustomer} open accounts.");

        var account = Account.Open(
            customer.Id, request.Currency, request.OpeningBalance, Enum.Parse<AccountType>(request.Type));

        await _accountRepository.AddAsync(account, cancellationToken);
        if (account.Balance.Amount > 0)
            await _ledgerRepository.AddRangeAsync([LedgerEntry.OpeningDeposit(account)], cancellationToken);

        _auditLog.Record("account.opened", "Account", account.Id.ToString(),
            $"{account.Type} account {account.AccountNumber} with {account.Balance}");
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return AccountDto.FromDomain(account);
    }
}