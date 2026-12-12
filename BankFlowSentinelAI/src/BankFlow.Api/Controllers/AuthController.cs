using BankFlow.Application.Auth.GetCurrentUser;
using BankFlow.Application.Auth.SignIn;
using BankFlow.Application.Auth.SignUp;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace BankFlow.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(SignUpUseCase signUp, SignInUseCase signIn, GetCurrentUserUseCase getCurrentUser) : ControllerBase
{
    [HttpPost("register")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimits.Credentials)]
    public async Task<IActionResult> Register([FromBody] SignUpRequest request, CancellationToken cancellationToken) =>
        Created("/api/auth/me", await signUp.ExecuteAsync(request, cancellationToken));

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimits.Credentials)]
    public async Task<IActionResult> Login([FromBody] SignInRequest request, CancellationToken cancellationToken) =>
        Ok(await signIn.ExecuteAsync(request, cancellationToken));

    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken cancellationToken) =>
        Ok(await getCurrentUser.ExecuteAsync(new GetCurrentUserRequest(), cancellationToken));
}
