using BankFlow.Application.Abstractions;
using BankFlow.Application.Abstractions.Audit;
using BankFlow.Application.Abstractions.Customers;
using BankFlow.Application.Abstractions.Identity;
using BankFlow.Application.Common;
using BankFlow.Domain.Customers;
using BankFlow.Domain.Identity;
using FluentValidation;

namespace BankFlow.Application.Auth.SignUp;

public sealed record SignUpRequest(string FullName, string Email, string Password);

public sealed class SignUpRequestValidator : AbstractValidator<SignUpRequest>
{
    public SignUpRequestValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Full name is required.")
            .MaximumLength(200);

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .MaximumLength(320)
            .EmailAddress().WithMessage("Email must be a valid email address.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required.")
            .MinimumLength(10).WithMessage("Password must be at least 10 characters.")
            .MaximumLength(128).WithMessage("Password cannot exceed 128 characters.")
            .Must(p => p is null || (p.Any(char.IsLetter) && p.Any(char.IsDigit)))
            .WithMessage("Password must contain a letter and a number.");
    }
}

/// <summary>Creates a customer and their login together, then signs them in.</summary>
public sealed class SignUpUseCase(
    ICustomerRepository customers,
    IUserRepository users,
    IPasswordHasher passwordHasher,
    ITokenIssuer tokenIssuer,
    IAuditLog audit,
    IUnitOfWork unitOfWork,
    IValidator<SignUpRequest> validator) : IUseCase<SignUpRequest, AuthResult>
{
    public async Task<AuthResult> ExecuteAsync(SignUpRequest request, CancellationToken cancellationToken = default)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);

        if (await customers.ExistsWithEmailAsync(request.Email, cancellationToken)
            || await users.GetByEmailAsync(request.Email, cancellationToken) is not null)
            throw new ConflictException("This email is already registered. Sign in instead.");

        var customer = Customer.Create(request.FullName, request.Email);
        var user = User.ForCustomer(customer, passwordHasher.Hash(request.Password));

        await customers.AddAsync(customer, cancellationToken);
        await users.AddAsync(user, cancellationToken);
        audit.Record("customer.registered", "Customer", customer.Id.ToString(), "Signed up online", user.Email);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var token = tokenIssuer.Issue(user);
        return new AuthResult(token.Value, token.ExpiresAtUtc, UserDto.FromDomain(user));
    }
}
