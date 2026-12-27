using Microsoft.AspNetCore.Mvc;
using SlackWater.Application.Results;

namespace SlackWater.Api.Http;

internal static class Failures
{
    private const string ViolationsKey = "violations";

    public static ActionResult Answer<T>(this ControllerBase controller, Result<T> result, int status = StatusCodes.Status200OK)
        where T : class =>
        result.Match<ActionResult>(
            value => controller.StatusCode(status, value),
            failure => Problem(controller, failure));

    private static ActionResult Problem(ControllerBase controller, Failure failure)
    {
        if (failure.Kind == FailureKind.Invalid)
        {
            return controller.BadRequest(new ValidationProblemDetails(failure.Errors)
            {
                Status = StatusCodes.Status400BadRequest,
                Detail = failure.Detail,
            });
        }

        var status = failure.Kind switch
        {
            FailureKind.NotFound => StatusCodes.Status404NotFound,
            FailureKind.Conflict => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status422UnprocessableEntity,
        };
        var extensions = failure.Kind == FailureKind.RulesBroken
            ? new Dictionary<string, object?> { [ViolationsKey] = failure.Violations }
            : null;
        return controller.Problem(failure.Detail, statusCode: status, extensions: extensions);
    }
}
