using BankFlow.Application.Abstractions;
using BankFlow.Application.Abstractions.Audit;
using BankFlow.Application.Abstractions.Identity;
using BankFlow.Application.Common;
using BankFlow.Application.Observability;
using FluentValidation;

namespace BankFlow.Application.Auth.SignIn;

public sealed record SignInRequest(string Email, string Password);

public sealed class SignInRequestValidator : AbstractValidator<SignInRequest>
{
    public SignInRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().WithMessage("Email is required.").MaximumLength(320);
        RuleFor(x => x.Password).NotEmpty().WithMessage("Password is required.").MaximumLength(128);
    }
}

public sealed class SignInUseCase(
    IUserRepository users,
    IPasswordHasher passwordHasher,
    ITokenIssuer tokenIssuer,
    IAuditLog audit,
    IUnitOfWork unitOfWork,
    BankFlowTelemetry telemetry,
    TimeProvider clock,
    IValidator<SignInRequest> validator) : IUseCase<SignInRequest, AuthResult>
{
    // One message for every failure, so it never reveals which emails exist or are locked.
    private const string FailureMessage =
        "Email or password is incorrect. After several failed attempts, sign-in pauses for 15 minutes.";

    public async Task<AuthResult> ExecuteAsync(SignInRequest request, CancellationToken cancellationToken = default)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);

        var now = clock.GetUtcNow().UtcDateTime;
        var user = await users.GetByEmailAsync(request.Email, cancellationToken);

        if (user is null)
        {
            // Spend about the same time as a real check, so timing doesn't reveal unknown emails.
            passwordHasher.Hash(request.Password);
            throw Failed();
        }

        var passwordMatches = passwordHasher.Verify(user.PasswordHash, request.Password);

        if (user.IsLockedOut(now))
            throw Failed();

        if (!passwordMatches)
        {
            user.RecordFailedLogin(now);
            audit.Record("signin.failed", "User", user.Id.ToString(),
                user.IsLockedOut(now) ? "Wrong password; sign-in paused" : "Wrong password", user.Email);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            throw Failed();
        }

        user.RecordSuccessfulLogin();
        audit.Record("signin.succeeded", "User", user.Id.ToString(), "Signed in", user.Email);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var token = tokenIssuer.Issue(user);
        return new AuthResult(token.Value, token.ExpiresAtUtc, UserDto.FromDomain(user));
    }

    private AuthenticationFailedException Failed()
    {
        telemetry.SignInFailed();
        return new AuthenticationFailedException(FailureMessage);
    }
}
