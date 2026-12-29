using Microsoft.AspNetCore.Diagnostics;

namespace SlackWater.Api.Http;

/// <summary>A request the server refuses to read, such as one too large, is the sender's error and not the server's.</summary>
internal sealed class BadRequestExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not BadHttpRequestException refused)
        {
            return false;
        }

        await Results.Problem(statusCode: refused.StatusCode).ExecuteAsync(httpContext);
        return true;
    }
}
