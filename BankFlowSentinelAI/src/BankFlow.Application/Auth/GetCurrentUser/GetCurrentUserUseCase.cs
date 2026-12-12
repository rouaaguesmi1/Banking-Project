using BankFlow.Application.Abstractions.Identity;
using BankFlow.Application.Common;

namespace BankFlow.Application.Auth.GetCurrentUser;

public sealed record GetCurrentUserRequest;

public sealed class GetCurrentUserUseCase(ICurrentUser currentUser, IUserRepository users)
    : IUseCase<GetCurrentUserRequest, UserDto>
{
    public async Task<UserDto> ExecuteAsync(GetCurrentUserRequest request, CancellationToken cancellationToken = default)
    {
        var user = currentUser.UserId is { } id ? await users.GetByIdAsync(id, cancellationToken) : null;
        return user is null
            ? throw new AuthenticationFailedException("Sign in again to continue.")
            : UserDto.FromDomain(user);
    }
}
