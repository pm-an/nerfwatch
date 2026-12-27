using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SlackWater.Application.Common;

namespace SlackWater.Api.Http;

internal static class ResultMapping
{
    private const string ViolationsKey = "violations";

    public static ActionResult<T> ToResponse<T>(this ControllerBase controller, Result<T> result, int status = StatusCodes.Status200OK) =>
        result.Match<ActionResult<T>>(value => controller.StatusCode(status, value), failure => controller.ToProblem(failure));

    private static ActionResult ToProblem(this ControllerBase controller, Failure failure) => failure switch
    {
        InvalidInput input => controller.ToValidationProblem(input),
        UnknownCall => controller.Problem(ErrorTexts.UnknownCall, statusCode: StatusCodes.Status404NotFound),
        StaleRevision => controller.Problem(ErrorTexts.StaleRevision, statusCode: StatusCodes.Status409Conflict),
        CallIsCancelled => controller.Problem(ErrorTexts.CallIsCancelled, statusCode: StatusCodes.Status409Conflict),
        BrokenRules rules => controller.Problem(
            ErrorTexts.BrokenRules,
            statusCode: StatusCodes.Status422UnprocessableEntity,
            extensions: new Dictionary<string, object?> { [ViolationsKey] = rules.Codes }),
        _ => throw new InvalidOperationException($"There is no answer for {failure.GetType().Name}."),
    };

    private static ActionResult ToValidationProblem(this ControllerBase controller, InvalidInput input)
    {
        var errors = new ModelStateDictionary();
        foreach (var (field, messages) in input.Errors)
        {
            foreach (var message in messages)
            {
                errors.AddModelError(field, message);
            }
        }

        return controller.ValidationProblem(errors);
    }
}
