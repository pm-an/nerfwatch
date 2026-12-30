using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SlackWater.Application.Common;

namespace SlackWater.Api.Controllers;

[ApiController]
public abstract class ApiController : ControllerBase
{
    private protected ActionResult<T> Answer<T>(Result<T> result, int status = StatusCodes.Status200OK)
        where T : class =>
        result.Failure is { } failure ? Refuse(failure) : StatusCode(status, result.Value);

    private ActionResult Refuse(Failure failure)
    {
        if (failure.Kind == FailureKind.Invalid)
        {
            var errors = new ModelStateDictionary();
            foreach (var (field, messages) in failure.Fields)
            {
                foreach (var message in messages)
                {
                    errors.AddModelError(field, message);
                }
            }

            return ValidationProblem(errors);
        }

        var status = failure.Kind switch
        {
            FailureKind.NotFound => StatusCodes.Status404NotFound,
            FailureKind.Conflict => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status422UnprocessableEntity,
        };
        var extensions = failure.Violations.Count > 0
            ? new Dictionary<string, object?> { ["violations"] = failure.Violations }
            : null;
        return Problem(failure.Detail, statusCode: status, extensions: extensions);
    }
}
