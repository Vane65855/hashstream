using System.Globalization;
using Microsoft.AspNetCore.Diagnostics;
using RabbitMQ.Client.Exceptions;

namespace HashStream.Api;

public sealed class BrokerUnavailableExceptionHandler : IExceptionHandler
{
    private const int RetryAfterSeconds = 10;

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not (BrokerUnreachableException or AlreadyClosedException or PublishException))
        {
            return false;
        }

        httpContext.Response.Headers.RetryAfter = RetryAfterSeconds.ToString(CultureInfo.InvariantCulture);
        await Results.Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Message broker unavailable",
                detail: "The message broker cannot be reached right now; retry shortly.")
            .ExecuteAsync(httpContext);
        return true;
    }
}
