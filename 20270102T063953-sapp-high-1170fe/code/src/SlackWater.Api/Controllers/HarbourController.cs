using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Common;

namespace SlackWater.Api.Controllers;

[ApiController]
public abstract class HarbourController : ControllerBase
{
    /// <summary>The answer with the given status, or the problem document for the failure.</summary>
    protected ActionResult<T> Answer<T>(Outcome<T> outcome, int status = StatusCodes.Status200OK)
        where T : class =>
        outcome.IsSuccess ? StatusCode(status, outcome.Value) : ProblemFor(outcome.Failure);

    protected ActionResult ProblemFor(Failure failure) => failure switch
    {
        Failure.InvalidInput invalid => ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]>(invalid.Errors))),
        Failure.NotFound => Problem(ProblemTexts.UnknownCall, statusCode: StatusCodes.Status404NotFound),
        Failure.Conflict => Problem(ProblemTexts.CallChanged, statusCode: StatusCodes.Status409Conflict),
        Failure.BrokenRules broken => Problem(
            ProblemTexts.RulesBroken,
            statusCode: StatusCodes.Status422UnprocessableEntity,
            extensions: new Dictionary<string, object?> { [ProblemTexts.Violations] = broken.Violations }),
        Failure.Unavailable => Problem(ProblemTexts.DatabaseDown, statusCode: StatusCodes.Status503ServiceUnavailable),
        _ => throw new ArgumentOutOfRangeException(nameof(failure)),
    };
}
