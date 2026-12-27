using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SlackWater.Application.Common;

namespace SlackWater.Api.Http;

internal static class ProblemAnswers
{
    private const string ViolationsMember = "violations";

    public static ActionResult From(ControllerBase controller, Failure failure) => failure switch
    {
        InvalidInput invalid => controller.ValidationProblem(new ValidationProblemDetails(
            invalid.Errors.ToDictionary(error => JsonNamingPolicy.CamelCase.ConvertName(error.Key), error => error.Value))),
        NotFound notFound => controller.Problem(notFound.Detail, statusCode: StatusCodes.Status404NotFound),
        Conflict conflict => controller.Problem(conflict.Detail, statusCode: StatusCodes.Status409Conflict),
        RulesBroken broken => controller.Problem(
            ErrorTexts.RulesBroken,
            statusCode: StatusCodes.Status422UnprocessableEntity,
            extensions: new Dictionary<string, object?> { [ViolationsMember] = broken.Violations }),
        _ => throw new ArgumentOutOfRangeException(nameof(failure)),
    };

    /// <summary>Gives every failed answer without a body a problem document, whatever the client says it accepts.</summary>
    public static void UseProblemDocuments(this WebApplication app)
    {
        app.UseExceptionHandler(new ExceptionHandlerOptions
        {
            ExceptionHandler = WriteAsync,
            StatusCodeSelector = exception => exception is BadHttpRequestException bad ? bad.StatusCode : StatusCodes.Status500InternalServerError,
        });
        app.UseStatusCodePages(context => WriteAsync(context.HttpContext));
    }

    private static Task WriteAsync(HttpContext context) =>
        Results.Problem(statusCode: context.Response.StatusCode).ExecuteAsync(context);
}
