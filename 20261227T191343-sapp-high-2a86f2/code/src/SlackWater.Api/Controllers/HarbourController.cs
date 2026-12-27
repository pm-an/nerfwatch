using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Common;

namespace SlackWater.Api.Controllers;

/// <summary>Translates the result of a use case to an HTTP answer.</summary>
[ApiController]
public abstract class HarbourController : ControllerBase
{
    private const string ViolationsKey = "violations";

    protected ActionResult<T> Answer<T>(Result<T> result, int successStatus = StatusCodes.Status200OK)
    {
        ArgumentNullException.ThrowIfNull(result);
        return result.Match<ActionResult<T>>(value => StatusCode(successStatus, value), failure => Refuse(failure));
    }

    private ActionResult Refuse(Failure failure) => failure switch
    {
        Failure.Invalid invalid => ValidationProblem(new ValidationProblemDetails(invalid.Errors.ToDictionary())),
        Failure.NotFound missing => Problem(missing.Detail, statusCode: StatusCodes.Status404NotFound),
        Failure.Conflict conflict => Problem(conflict.Detail, statusCode: StatusCodes.Status409Conflict),
        Failure.RulesBroken broken => Problem(
            ApiTexts.RulesBroken,
            statusCode: StatusCodes.Status422UnprocessableEntity,
            extensions: new Dictionary<string, object?> { [ViolationsKey] = broken.Violations }),
        _ => throw new InvalidOperationException($"There is no answer for {failure.GetType().Name}."),
    };
}
