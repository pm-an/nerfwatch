using System.Diagnostics;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SlackWater.Application.Common;

namespace SlackWater.Api.Http;

internal static class ResultExtensions
{
    private const string ViolationsKey = "violations";

    public static ActionResult<T> ToActionResult<T>(
        this Result<T> result,
        ControllerBase controller,
        int successStatus = StatusCodes.Status200OK) =>
        result.Match<ActionResult<T>>(
            value => controller.StatusCode(successStatus, value),
            failure => controller.ToProblem(failure));

    private static ActionResult ToProblem(this ControllerBase controller, Failure failure) => failure switch
    {
        InvalidInput invalid => controller.ValidationProblem(ToModelState(invalid)),
        NotFound notFound => controller.Problem(notFound.Detail, statusCode: StatusCodes.Status404NotFound),
        Conflict conflict => controller.Problem(conflict.Detail, statusCode: StatusCodes.Status409Conflict),
        RulesBroken broken => controller.Problem(
            HttpTexts.RulesBroken,
            statusCode: StatusCodes.Status422UnprocessableEntity,
            extensions: new Dictionary<string, object?> { [ViolationsKey] = broken.Violations }),
        _ => throw new UnreachableException(),
    };

    private static ModelStateDictionary ToModelState(InvalidInput invalid)
    {
        var state = new ModelStateDictionary();
        foreach (var (field, message) in invalid.Errors.SelectMany(error => error.Value.Select(text => (error.Key, text))))
        {
            state.AddModelError(JsonNamingPolicy.CamelCase.ConvertName(field), message);
        }

        return state;
    }
}
