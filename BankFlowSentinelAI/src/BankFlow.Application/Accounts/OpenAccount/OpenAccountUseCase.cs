using BankFlow.Application.Abstractions;
using BankFlow.Application.Abstractions.Accounts;
using BankFlow.Application.Abstractions.Customers;
using BankFlow.Application.Accounts.Dtos;
using BankFlow.Application.Common;
using BankFlow.Domain.Accounts;
using BankFlow.Domain.Customers;
using FluentValidation;

namespace BankFlow.Application.Accounts.OpenAccount;

public sealed class OpenAccountUseCase : IUseCase<OpenAccountRequest, AccountDto>
{
    private readonly ICustomerRepository _customerRepository;
    private readonly IAccountRepository _accountRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<OpenAccountRequest> _validator;

    public OpenAccountUseCase(
        ICustomerRepository customerRepository,
        IAccountRepository accountRepository,
        IUnitOfWork unitOfWork,
        IValidator<OpenAccountRequest> validator)
    {
        _customerRepository = customerRepository;
        _accountRepository = accountRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<AccountDto> ExecuteAsync(OpenAccountRequest request, CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(request, cancellationToken);

        var customerId = new CustomerId(request.CustomerId);
        var customer = await _customerRepository.GetByIdAsync(customerId, cancellationToken)
            ?? throw new NotFoundException($"Customer '{request.CustomerId}' was not found.");

        var account = Account.Open(customer.Id, request.Currency, request.OpeningBalance);

        await _accountRepository.AddAsync(account, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return AccountDto.FromDomain(account);
    }
}