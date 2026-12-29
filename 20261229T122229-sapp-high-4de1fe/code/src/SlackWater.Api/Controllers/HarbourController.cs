using Microsoft.AspNetCore.Mvc;
using SlackWater.Application.Common;

namespace SlackWater.Api.Controllers;

[ApiController]
public abstract class HarbourController : ControllerBase
{
    protected ActionResult Answer<T>(Result<T> result, int success = StatusCodes.Status200OK) =>
        result.Match<ActionResult>(value => StatusCode(success, value), Refuse);

    private ObjectResult Refuse(Failure failure)
    {
        var status = failure.Kind switch
        {
            FailureKind.Invalid => StatusCodes.Status400BadRequest,
            FailureKind.NotFound => StatusCodes.Status404NotFound,
            FailureKind.Conflict => StatusCodes.Status409Conflict,
            FailureKind.RulesBroken => StatusCodes.Status422UnprocessableEntity,
            _ => throw new ArgumentOutOfRangeException(nameof(failure), failure.Kind, null),
        };
        var extensions = new Dictionary<string, object?>();
        if (failure.Errors is not null)
        {
            extensions["errors"] = failure.Errors;
        }

        if (failure.Violations is not null)
        {
            extensions["violations"] = failure.Violations;
        }

        return Problem(detail: failure.Message, statusCode: status, extensions: extensions);
    }
}
