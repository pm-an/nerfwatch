using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SlackWater.Application.Common;

namespace SlackWater.Api.Http;

/// <summary>Turns the result of a use case into an HTTP answer.</summary>
[ApiController]
public abstract class HarbourController : ControllerBase
{
    protected ActionResult<T> Answer<T>(Result<T> result, int statusCode = StatusCodes.Status200OK) =>
        result.Match<ActionResult<T>>(
            value => StatusCode(statusCode, value),
            failure => Refuse(failure));

    private ActionResult Refuse(Failure failure) => failure switch
    {
        InvalidInput invalid => ValidationProblem(ToModelState(invalid)),
        UnknownCall => Problem(statusCode: StatusCodes.Status404NotFound, title: ProblemTexts.UnknownCall),
        OutdatedCall => Problem(statusCode: StatusCodes.Status409Conflict, title: ProblemTexts.OutdatedCall),
        BrokenRules broken => Problem(
            statusCode: StatusCodes.Status422UnprocessableEntity,
            title: ProblemTexts.BrokenRules,
            extensions: new Dictionary<string, object?> { [ProblemTexts.Violations] = broken.Violations }),
        _ => throw new ArgumentOutOfRangeException(nameof(failure), failure, null),
    };

    private static ModelStateDictionary ToModelState(InvalidInput invalid)
    {
        var state = new ModelStateDictionary();
        foreach (var (field, messages) in invalid.Errors)
        {
            foreach (var message in messages)
            {
                state.AddModelError(field, message);
            }
        }

        return state;
    }
}
