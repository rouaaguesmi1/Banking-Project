using BankFlow.Application.Customers.RegisterCustomer;
using Microsoft.AspNetCore.Mvc;

namespace BankFlow.Api.Controllers;

[ApiController]
[Route("api/customers")]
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