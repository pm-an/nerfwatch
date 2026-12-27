using Microsoft.AspNetCore.Mvc;
using SlackWater.Application.Common;

namespace SlackWater.Api.Controllers;

[ApiController]
public abstract class HarbourController : ControllerBase
{
    private const string ViolationsKey = "violations";

    protected IActionResult Respond<T>(Result<T> result, int success = StatusCodes.Status200OK)
    {
        ArgumentNullException.ThrowIfNull(result);
        return result.Failure switch
        {
            null => StatusCode(success, result.Value),
            Failure.Invalid invalid => ValidationProblem(new ValidationProblemDetails(invalid.Errors)),
            Failure.NotFound missing => Problem(missing.Detail, statusCode: StatusCodes.Status404NotFound),
            Failure.Conflict conflict => Problem(conflict.Detail, statusCode: StatusCodes.Status409Conflict),
            Failure.Rejected rejected => Problem(
                statusCode: StatusCodes.Status422UnprocessableEntity,
                extensions: new Dictionary<string, object?> { [ViolationsKey] = rejected.Violations }),
            _ => throw new InvalidOperationException($"Unknown failure {result.Failure}."),
        };
    }
}
