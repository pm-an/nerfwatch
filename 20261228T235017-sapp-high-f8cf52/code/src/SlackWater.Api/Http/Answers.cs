using Microsoft.AspNetCore.Mvc;
using SlackWater.Application.Common;

namespace SlackWater.Api.Http;

/// <summary>Turns the result of a use case into a response.</summary>
internal static class Answers
{
    private const string ViolationsKey = "violations";

    public static ActionResult<T> Answer<T>(this ControllerBase controller, Result<T> result, int success = 200)
        where T : class =>
        result.Failure is { } failure
            ? controller.Problem(failure)
            : controller.StatusCode(success, result.Value);

    private static ObjectResult Problem(this ControllerBase controller, Failure failure)
    {
        if (failure.Errors is { } errors)
        {
            return new BadRequestObjectResult(new ValidationProblemDetails(errors)
            {
                Status = StatusCodes.Status400BadRequest,
                Detail = failure.Detail,
            });
        }

        var status = failure.Kind switch
        {
            FailureKind.NotFound => StatusCodes.Status404NotFound,
            FailureKind.Conflict => StatusCodes.Status409Conflict,
            FailureKind.RulesBroken => StatusCodes.Status422UnprocessableEntity,
            _ => StatusCodes.Status400BadRequest,
        };
        var response = controller.Problem(detail: failure.Detail, statusCode: status);
        if (failure.Violations is { } violations && response.Value is ProblemDetails problem)
        {
            problem.Extensions[ViolationsKey] = violations;
        }

        return response;
    }
}
