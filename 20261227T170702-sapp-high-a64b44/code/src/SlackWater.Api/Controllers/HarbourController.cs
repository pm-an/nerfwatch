using Microsoft.AspNetCore.Mvc;
using SlackWater.Application.Common;

namespace SlackWater.Api.Controllers;

/// <summary>Turns the answers of handlers into HTTP answers.</summary>
[ApiController]
public abstract class HarbourController : ControllerBase
{
    protected async Task<ActionResult<TResponse>> SendAsync<TRequest, TResponse>(
        IHandler<TRequest, TResponse> handler,
        TRequest request,
        CancellationToken cancellationToken,
        int successStatus = StatusCodes.Status200OK)
        where TResponse : class
    {
        ArgumentNullException.ThrowIfNull(handler);
        var result = await handler.HandleAsync(request, cancellationToken);
        return result.Match(value => StatusCode(successStatus, value), Refuse);
    }

    private ObjectResult Refuse(Failure failure) => failure switch
    {
        Failure.Invalid invalid => Problem(
            ErrorTexts.InvalidRequest,
            statusCode: StatusCodes.Status400BadRequest,
            extensions: new Dictionary<string, object?> { ["errors"] = invalid.Errors }),
        Failure.NotFound missing => Problem(missing.Reason, statusCode: StatusCodes.Status404NotFound),
        Failure.Conflict conflict => Problem(conflict.Reason, statusCode: StatusCodes.Status409Conflict),
        Failure.BrokenRules broken => Problem(
            ErrorTexts.RulesBroken,
            statusCode: StatusCodes.Status422UnprocessableEntity,
            extensions: new Dictionary<string, object?> { ["violations"] = broken.Codes }),
        _ => throw new InvalidOperationException($"There is no answer for {failure.GetType().Name}."),
    };
}
