using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using SlackWater.Application.Common;

namespace SlackWater.Api.Http;

/// <summary>Turns a refusal into an HTTP status and a problem document.</summary>
internal static class ProblemAnswers
{
    private const string ViolationsField = "violations";

    /// <summary>A body that breaks off or is too large is the fault of the caller, all else is ours.</summary>
    public static ExceptionHandlerOptions ForExceptions { get; } = new()
    {
        StatusCodeSelector = exception => exception is BadHttpRequestException badRequest
            ? badRequest.StatusCode
            : StatusCodes.Status500InternalServerError,
    };

    public static ProblemDetails For(Failure failure) => failure switch
    {
        Failure.Invalid invalid => WithStatus(
            StatusCodes.Status400BadRequest, new ValidationProblemDetails(InCamelCase(invalid.Errors))),
        Failure.NotFound notFound => WithStatus(
            StatusCodes.Status404NotFound, new ProblemDetails { Detail = notFound.Reason }),
        Failure.Conflict conflict => WithStatus(
            StatusCodes.Status409Conflict, new ProblemDetails { Detail = conflict.Reason }),
        Failure.RulesBroken broken => WithStatus(
            StatusCodes.Status422UnprocessableEntity,
            new ProblemDetails { Detail = ApiTexts.RulesBroken, Extensions = { [ViolationsField] = broken.Codes } }),
        _ => throw new ArgumentOutOfRangeException(nameof(failure)),
    };

    /// <summary>Fills in what every problem document has.</summary>
    public static ProblemDetails WithStatus(int status, ProblemDetails problem)
    {
        problem.Status = status;
        problem.Title ??= ReasonPhrases.GetReasonPhrase(status);
        return problem;
    }

    private static Dictionary<string, string[]> InCamelCase(IReadOnlyDictionary<string, string[]> errors) =>
        errors.ToDictionary(error => JsonNamingPolicy.CamelCase.ConvertName(error.Key), error => error.Value);
}
