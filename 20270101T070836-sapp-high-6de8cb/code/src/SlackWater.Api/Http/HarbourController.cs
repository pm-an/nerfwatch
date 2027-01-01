using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SlackWater.Application.Common;

namespace SlackWater.Api.Http;

[ApiController]
public abstract class HarbourController : ControllerBase
{
    private const string ViolationsKey = "violations";

    protected ActionResult<T> Answer<T>(Result<T> result, int successStatus = StatusCodes.Status200OK) =>
        result.Failure switch
        {
            null => StatusCode(successStatus, result.Value),
            InvalidInput invalid => Invalid(invalid),
            Missing missing => Problem(missing.Detail, statusCode: StatusCodes.Status404NotFound),
            Conflict conflict => Problem(conflict.Detail, statusCode: StatusCodes.Status409Conflict),
            RulesBroken broken => Problem(
                ErrorTexts.RulesBroken,
                statusCode: StatusCodes.Status422UnprocessableEntity,
                extensions: new Dictionary<string, object?> { [ViolationsKey] = broken.Violations }),
            _ => throw new InvalidOperationException($"Unknown failure {result.Failure.GetType().Name}."),
        };

    private ActionResult Invalid(InvalidInput invalid)
    {
        var state = new ModelStateDictionary();
        foreach (var (field, errors) in invalid.Errors)
        {
            foreach (var error in errors)
            {
                state.AddModelError(field, error);
            }
        }

        return ValidationProblem(state);
    }
}
