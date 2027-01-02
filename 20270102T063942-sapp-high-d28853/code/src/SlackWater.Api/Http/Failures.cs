using Microsoft.AspNetCore.Mvc;
using SlackWater.Application.Common;

namespace SlackWater.Api.Http;

internal static class Failures
{
    private const string ViolationsMember = "violations";

    public static ObjectResult Problem(this ControllerBase controller, Failure failure)
    {
        var status = failure.Kind switch
        {
            FailureKind.Invalid => StatusCodes.Status400BadRequest,
            FailureKind.NotFound => StatusCodes.Status404NotFound,
            FailureKind.Conflict => StatusCodes.Status409Conflict,
            FailureKind.Rejected => StatusCodes.Status422UnprocessableEntity,
            _ => StatusCodes.Status500InternalServerError,
        };
        Dictionary<string, object?>? extensions = failure.Violations.Count > 0
            ? new() { [ViolationsMember] = failure.Violations }
            : null;
        return controller.Problem(detail: failure.Detail, statusCode: status, extensions: extensions);
    }

    public static ActionResult<T> Answer<T>(this ControllerBase controller, Result<T> result)
        where T : class =>
        result.Match<ActionResult<T>>(value => controller.Ok(value), failure => controller.Problem(failure));

    public static ActionResult<T> AnswerCreated<T>(this ControllerBase controller, Result<T> result)
        where T : class =>
        result.Match<ActionResult<T>>(
            value => controller.StatusCode(StatusCodes.Status201Created, value),
            failure => controller.Problem(failure));
}
