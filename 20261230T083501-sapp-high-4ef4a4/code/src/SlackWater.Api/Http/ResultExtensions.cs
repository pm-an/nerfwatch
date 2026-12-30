using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SlackWater.Application.Common;

namespace SlackWater.Api.Http;

internal static class ResultExtensions
{
    public static ActionResult<T> ToAnswer<T>(this Result<T> result, ControllerBase controller, int status = StatusCodes.Status200OK)
        where T : notnull =>
        result.Succeeded ? controller.StatusCode(status, result.Value) : ToProblem(controller, result.Failure);

    public static ActionResult ToProblem(this ControllerBase controller, Failure failure) => failure switch
    {
        Failure.Invalid invalid => controller.ValidationProblem(ToModelState(invalid)),
        Failure.NotFound missing => controller.Problem(missing.Detail, statusCode: StatusCodes.Status404NotFound),
        Failure.Conflict conflict => controller.Problem(conflict.Detail, statusCode: StatusCodes.Status409Conflict),
        Failure.BrokenRules broken => controller.Problem(
            HttpTexts.PlanBreaksRules,
            statusCode: StatusCodes.Status422UnprocessableEntity,
            extensions: new Dictionary<string, object?> { [HttpTexts.Violations] = broken.Codes }),
        Failure.Unavailable down => controller.Problem(down.Detail, statusCode: StatusCodes.Status503ServiceUnavailable),
        _ => throw new ArgumentOutOfRangeException(nameof(failure), failure, "This failure has no answer yet."),
    };

    private static ModelStateDictionary ToModelState(Failure.Invalid invalid)
    {
        var state = new ModelStateDictionary();
        foreach (var (property, texts) in invalid.Errors)
        {
            Array.ForEach(texts, text => state.AddModelError(JsonNamingPolicy.CamelCase.ConvertName(property), text));
        }

        return state;
    }
}
