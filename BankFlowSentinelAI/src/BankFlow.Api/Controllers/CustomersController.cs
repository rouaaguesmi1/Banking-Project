using BankFlow.Api.Auth;
using BankFlow.Application.Customers.RegisterCustomer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BankFlow.Api.Controllers;

/// <summary>Staff can create a customer record directly. Customers sign themselves up through /api/auth/register.</summary>
[ApiController]
[Route("api/customers")]
[Authorize(Policies.Analyst)]
public class CustomersController : ControllerBase
{
    private readonly RegisterCustomerUseCase _registerCustomerUseCase;

    public CustomersController(RegisterCustomerUseCase registerCustomerUseCase)
    {
        _registerCustomerUseCase = registerCustomerUseCase;
    }

    [HttpPost]
    public async Task<IActionResult> Register([FromBody] RegisterCustomerRequest request, CancellationToken cancellationToken)
    {
        var result = await _registerCustomerUseCase.ExecuteAsync(request, cancellationToken);
        return Created($"/api/customers/{result.Id}", result);
    }
}
