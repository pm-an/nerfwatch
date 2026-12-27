using System.Diagnostics;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SlackWater.Application.Abstractions;

namespace SlackWater.Api.Http;

internal static class ResultExtensions
{
    private const string Violations = "violations";

    public static ActionResult ToAnswer<T>(this Result<T> result, int successStatus = StatusCodes.Status200OK) =>
        result.Match<ActionResult>(value => new ObjectResult(value) { StatusCode = successStatus }, ToProblem);

    public static ActionResult ToEmptyAnswer<T>(this Result<T> result) =>
        result.Match(_ => new OkResult(), ToProblem);

    private static ActionResult ToProblem(Failure failure) => failure switch
    {
        Failure.Invalid invalid => new BadRequestObjectResult(new ValidationProblemDetails(ToCamelCase(invalid.Errors))
        {
            Status = StatusCodes.Status400BadRequest,
        }),
        Failure.NotFound => Problem(StatusCodes.Status404NotFound, ProblemTexts.UnknownCall),
        Failure.Conflict => Problem(StatusCodes.Status409Conflict, ProblemTexts.Conflict),
        Failure.RulesBroken broken => Problem(
            StatusCodes.Status422UnprocessableEntity, ProblemTexts.RulesBroken, new() { [Violations] = broken.Violations }),
        Failure.Unavailable => Problem(StatusCodes.Status503ServiceUnavailable, ProblemTexts.Unavailable),
        _ => throw new UnreachableException(),
    };

    private static ObjectResult Problem(int status, string title, Dictionary<string, object?>? extensions = null) =>
        new(new ProblemDetails { Status = status, Title = title, Extensions = extensions ?? [] }) { StatusCode = status };

    private static Dictionary<string, string[]> ToCamelCase(IReadOnlyDictionary<string, string[]> errors) =>
        errors.ToDictionary(error => JsonNamingPolicy.CamelCase.ConvertName(error.Key), error => error.Value);
}
