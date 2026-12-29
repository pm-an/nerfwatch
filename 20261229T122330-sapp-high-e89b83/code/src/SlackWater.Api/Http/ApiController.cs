using Microsoft.AspNetCore.Mvc;
using SlackWater.Application.Common;

namespace SlackWater.Api.Http;

[ApiController]
public abstract class ApiController : ControllerBase
{
    protected ActionResult<T> Answer<T>(Result<T> result, int successStatus = StatusCodes.Status200OK) => result switch
    {
        Result<T>.Success success => StatusCode(successStatus, success.Value),
        Result<T>.Refused refused => Refuse(refused.Failure),
        _ => throw new InvalidOperationException($"Unknown result {result}."),
    };

    private ObjectResult Refuse(Failure failure) => failure switch
    {
        Failure.InvalidInput invalid => Problem(new ValidationProblemDetails(new Dictionary<string, string[]>(invalid.Errors)), StatusCodes.Status400BadRequest),
        Failure.UnknownCall => Problem(ProblemTexts.UnknownCall, statusCode: StatusCodes.Status404NotFound),
        Failure.ChangedCall => Problem(ProblemTexts.ChangedCall, statusCode: StatusCodes.Status409Conflict),
        Failure.BrokenRules broken => Problem(
            ProblemTexts.BrokenRules,
            statusCode: StatusCodes.Status422UnprocessableEntity,
            extensions: new Dictionary<string, object?> { ["violations"] = broken.Violations }),
        _ => throw new InvalidOperationException($"Unknown failure {failure}."),
    };

    private static ObjectResult Problem(ProblemDetails problem, int status) => new(problem) { StatusCode = status };
}
