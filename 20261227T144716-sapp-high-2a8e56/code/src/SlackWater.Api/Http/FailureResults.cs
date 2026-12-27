using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SlackWater.Application.Common;

namespace SlackWater.Api.Http;

internal static class FailureResults
{
    private const string ViolationsMember = "violations";

    public static ActionResult<T> ToResult<T>(this ControllerBase controller, Outcome<T> outcome) =>
        controller.ToResult(outcome, value => controller.Ok(value));

    public static ActionResult<T> ToResult<T>(this ControllerBase controller, Outcome<T> outcome, Func<T, ActionResult> onSuccess) =>
        outcome.Match(onSuccess, controller.ToProblem);

    private static ActionResult ToProblem(this ControllerBase controller, Failure failure) => failure switch
    {
        Failure.Invalid invalid => controller.ValidationProblem(ToModelState(invalid)),
        Failure.UnknownCall => controller.Problem(ProblemTexts.UnknownCall, statusCode: StatusCodes.Status404NotFound),
        Failure.Conflict => controller.Problem(ProblemTexts.Conflict, statusCode: StatusCodes.Status409Conflict),
        Failure.RulesBroken broken => controller.Problem(
            ProblemTexts.RulesBroken,
            statusCode: StatusCodes.Status422UnprocessableEntity,
            extensions: new Dictionary<string, object?> { [ViolationsMember] = broken.Violations }),
        _ => throw new InvalidOperationException($"No answer for {failure.GetType().Name}."),
    };

    private static ModelStateDictionary ToModelState(Failure.Invalid invalid)
    {
        var state = new ModelStateDictionary();
        foreach (var error in invalid.Errors)
        {
            state.AddModelError(error.PropertyName, error.ErrorMessage);
        }

        return state;
    }
}
