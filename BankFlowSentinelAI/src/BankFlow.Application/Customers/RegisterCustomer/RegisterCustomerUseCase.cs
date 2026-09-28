using BankFlow.Application.Abstractions;
using BankFlow.Application.Abstractions.Customers;
using BankFlow.Application.Common;
using BankFlow.Application.Customers.Dtos;
using BankFlow.Domain.Customers;
using FluentValidation;

namespace BankFlow.Application.Customers.RegisterCustomer;

public sealed class RegisterCustomerUseCase : IUseCase<RegisterCustomerRequest, CustomerDto>
{
    private readonly ICustomerRepository _customerRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<RegisterCustomerRequest> _validator;

    public RegisterCustomerUseCase(
        ICustomerRepository customerRepository,
        IUnitOfWork unitOfWork,
        IValidator<RegisterCustomerRequest> validator)
    {
        _customerRepository = customerRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<CustomerDto> ExecuteAsync(RegisterCustomerRequest request, CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(request, cancellationToken);

        if (await _customerRepository.ExistsWithEmailAsync(request.Email, cancellationToken))
            throw new ConflictException($"A customer with email '{request.Email}' already exists.");

        var customer = Customer.Create(request.FullName, request.Email);

        await _customerRepository.AddAsync(customer, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return CustomerDto.FromDomain(customer);
    }
}