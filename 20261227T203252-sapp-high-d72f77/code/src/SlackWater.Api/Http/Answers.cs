using Microsoft.AspNetCore.Mvc;
using SlackWater.Application.Common;

namespace SlackWater.Api.Http;

internal static class Answers
{
    private const string ViolationsKey = "violations";

    public static ActionResult Answer<T>(this ControllerBase controller, Result<T> result, int status = StatusCodes.Status200OK)
        where T : class =>
        result.Match<ActionResult>(
            value => controller.StatusCode(status, value),
            failure => Describe(controller, failure));

    private static ActionResult Describe(ControllerBase controller, Failure failure) => failure.Kind switch
    {
        FailureKind.Invalid => controller.ValidationProblem(new ValidationProblemDetails(failure.Fields)
        {
            Title = failure.Message,
            Status = StatusCodes.Status400BadRequest,
        }),
        FailureKind.NotFound => controller.Problem(statusCode: StatusCodes.Status404NotFound, title: failure.Message),
        FailureKind.Conflict => controller.Problem(statusCode: StatusCodes.Status409Conflict, title: failure.Message),
        FailureKind.BrokenRules => controller.Problem(
            statusCode: StatusCodes.Status422UnprocessableEntity,
            title: failure.Message,
            extensions: new Dictionary<string, object?> { [ViolationsKey] = failure.Violations }),
        _ => throw new ArgumentOutOfRangeException(nameof(failure), failure.Kind, null),
    };
}
