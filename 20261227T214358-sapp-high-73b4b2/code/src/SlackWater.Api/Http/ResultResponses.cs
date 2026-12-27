using Microsoft.AspNetCore.Mvc;
using SlackWater.Application.Common;

namespace SlackWater.Api.Http;

internal static class ResultResponses
{
    public static IActionResult Answer<T>(
        this ControllerBase controller, Result<T> result, int status = StatusCodes.Status200OK) =>
        result.Match(value => controller.StatusCode(status, value), controller.Refusal);

    private static ObjectResult Refusal(this ControllerBase controller, Failure failure)
    {
        var status = failure.Kind switch
        {
            FailureKind.Invalid => StatusCodes.Status400BadRequest,
            FailureKind.NotFound => StatusCodes.Status404NotFound,
            FailureKind.Conflict => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status422UnprocessableEntity,
        };
        var problem = controller.ProblemDetailsFactory.CreateProblemDetails(
            controller.HttpContext, status, detail: failure.Detail);
        if (failure.Fields is not null)
        {
            problem.Extensions["errors"] = failure.Fields;
        }

        if (failure.Violations is not null)
        {
            problem.Extensions["violations"] = failure.Violations;
        }

        return new ObjectResult(problem) { StatusCode = status, ContentTypes = { "application/problem+json" } };
    }
}
