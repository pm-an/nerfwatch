using Microsoft.AspNetCore.Mvc;
using SlackWater.Application.Common;

namespace SlackWater.Api.Controllers;

[ApiController]
public abstract class HarbourController : ControllerBase
{
    private const string ViolationsKey = "violations";

    protected IActionResult Respond<T>(Result<T> result, int status = StatusCodes.Status200OK)
        where T : class =>
        result.Failure is { } failure ? Describe(failure) : StatusCode(status, result.Value);

    private static ObjectResult Describe(Failure failure)
    {
        var problem = failure.Kind == FailureKind.Invalid
            ? new ValidationProblemDetails(failure.Errors)
            : new ProblemDetails();
        problem.Title = failure.Message;
        problem.Status = failure.Kind switch
        {
            FailureKind.Invalid => StatusCodes.Status400BadRequest,
            FailureKind.NotFound => StatusCodes.Status404NotFound,
            FailureKind.Conflict => StatusCodes.Status409Conflict,
            FailureKind.BrokenRules => StatusCodes.Status422UnprocessableEntity,
            _ => throw new InvalidOperationException($"Unmapped failure {failure.Kind}."),
        };
        if (failure.Kind == FailureKind.BrokenRules)
        {
            problem.Extensions[ViolationsKey] = failure.Violations;
        }

        return new ObjectResult(problem) { StatusCode = problem.Status };
    }
}
