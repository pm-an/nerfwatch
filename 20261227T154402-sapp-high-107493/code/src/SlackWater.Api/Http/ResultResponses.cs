using Microsoft.AspNetCore.Mvc;
using SlackWater.Application.Common;

namespace SlackWater.Api.Http;

internal static class ResultResponses
{
    private const string ViolationsKey = "violations";

    public static ActionResult<T> ToResponse<T>(
        this ControllerBase controller,
        Result<T> result,
        int successStatus = StatusCodes.Status200OK) =>
        result.Failure is { } failure
            ? controller.ToProblem(failure)
            : controller.StatusCode(successStatus, result.Value);

    private static ActionResult ToProblem(this ControllerBase controller, Failure failure)
    {
        if (failure.Kind == FailureKind.Invalid)
        {
            return controller.BadRequest(new ValidationProblemDetails(failure.Fields)
            {
                Title = failure.Message,
                Status = StatusCodes.Status400BadRequest,
            });
        }

        var status = failure.Kind switch
        {
            FailureKind.NotFound => StatusCodes.Status404NotFound,
            FailureKind.Conflict => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status422UnprocessableEntity,
        };
        var problem = controller.ProblemDetailsFactory.CreateProblemDetails(
            controller.HttpContext, status, title: failure.Message);
        if (failure.Kind == FailureKind.RuleBroken)
        {
            problem.Extensions[ViolationsKey] = failure.Violations;
        }

        return new ObjectResult(problem) { StatusCode = status };
    }
}
