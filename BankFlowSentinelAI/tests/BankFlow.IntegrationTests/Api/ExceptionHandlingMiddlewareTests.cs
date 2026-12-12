using BankFlow.Api.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;

namespace BankFlow.IntegrationTests.Api;

public class ExceptionHandlingMiddlewareTests
{
    // SqlClient reports a cancelled query as a SqlException, not an OperationCanceledException.
    private static async Task<int> StatusAfterFailure(bool clientLeft)
    {
        var middleware = new ExceptionHandlingMiddleware(
            _ => throw new InvalidOperationException("Operation cancelled by user."),
            NullLogger<ExceptionHandlingMiddleware>.Instance);
        var context = new DefaultHttpContext { RequestAborted = new CancellationToken(canceled: clientLeft) };

        await middleware.InvokeAsync(context);
        return context.Response.StatusCode;
    }

    [Fact]
    public async Task WhenTheClientLeft_TheFailureIsNotAServerError() =>
        Assert.Equal(499, await StatusAfterFailure(clientLeft: true));

    [Fact]
    public async Task WhenTheClientIsWaiting_TheFailureIsAServerError() =>
        Assert.Equal(500, await StatusAfterFailure(clientLeft: false));
}
