using Microsoft.AspNetCore.Mvc;
using SlackWater.Application.Common;

namespace SlackWater.Api.Controllers;

[ApiController]
public abstract class HarbourController : ControllerBase
{
    private const string ViolationsKey = "violations";
    private const string BrokenRulesDetail = "The plan breaks rules of the harbour.";

    protected ActionResult<T> Answer<T>(Result<T> result, int successStatus = StatusCodes.Status200OK) =>
        result.Match<ActionResult<T>>(value => StatusCode(successStatus, value), failure => Refuse(failure));

    protected ActionResult Refuse(Failure failure) => failure switch
    {
        Failure.Invalid invalid => BadRequest(new ValidationProblemDetails(invalid.Errors.ToDictionary()) { Status = StatusCodes.Status400BadRequest }),
        Failure.NotFound notFound => Problem(notFound.Detail, statusCode: StatusCodes.Status404NotFound),
        Failure.Conflict conflict => Problem(conflict.Detail, statusCode: StatusCodes.Status409Conflict),
        Failure.BrokenRules broken => Problem(
            BrokenRulesDetail,
            statusCode: StatusCodes.Status422UnprocessableEntity,
            extensions: new Dictionary<string, object?> { [ViolationsKey] = broken.Violations }),
        Failure.Unavailable unavailable => Problem(unavailable.Detail, statusCode: StatusCodes.Status503ServiceUnavailable),
        _ => throw new ArgumentOutOfRangeException(nameof(failure), failure, null),
    };
}
