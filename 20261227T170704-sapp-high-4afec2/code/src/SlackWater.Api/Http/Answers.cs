using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SlackWater.Application.Common;

namespace SlackWater.Api.Http;

internal static class Answers
{
    private const string ViolationsKey = "violations";

    public static IActionResult ToAnswer<T>(this Result<T> result, int successStatus = StatusCodes.Status200OK)
        where T : class =>
        result.Succeeded
            ? new ObjectResult(result.Value) { StatusCode = successStatus }
            : new ObjectResult(ProblemFor(result.Failure));

    private static ProblemDetails ProblemFor(Failure failure) => failure switch
    {
        InvalidInput invalid => new ValidationProblemDetails(InJsonNames(invalid.Errors)) { Status = StatusCodes.Status400BadRequest },
        NotFound missing => Problem(StatusCodes.Status404NotFound, missing.Message),
        Conflict conflict => Problem(StatusCodes.Status409Conflict, conflict.Message),
        BrokenRules broken => new ProblemDetails
        {
            Status = StatusCodes.Status422UnprocessableEntity,
            Title = ApiTexts.PlanBreaksRules,
            Extensions = { [ViolationsKey] = broken.Violations },
        },
        _ => throw new InvalidOperationException($"No answer is known for {failure.GetType().Name}."),
    };

    private static ProblemDetails Problem(int status, string title) => new() { Status = status, Title = title };

    private static Dictionary<string, string[]> InJsonNames(IReadOnlyDictionary<string, string[]> errors) =>
        errors.ToDictionary(error => JsonNamingPolicy.CamelCase.ConvertName(error.Key), error => error.Value);
}
