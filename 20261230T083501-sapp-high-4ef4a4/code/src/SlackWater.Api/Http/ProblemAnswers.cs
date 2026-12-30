using Microsoft.AspNetCore.Diagnostics;

namespace SlackWater.Api.Http;

/// <summary>Gives every failed answer without a body a problem document, whatever the caller accepts.</summary>
internal static class ProblemAnswers
{
    public static IApplicationBuilder UseProblemAnswers(this IApplicationBuilder app) =>
        app
            .UseExceptionHandler(new ExceptionHandlerOptions
            {
                ExceptionHandler = context => WriteAsync(context, context.Response.StatusCode),
                StatusCodeSelector = exception =>
                    exception is BadHttpRequestException bad ? bad.StatusCode : StatusCodes.Status500InternalServerError,
            })
            .UseStatusCodePages(context => WriteAsync(context.HttpContext, context.HttpContext.Response.StatusCode));

    private static Task WriteAsync(HttpContext context, int status) => Results.Problem(statusCode: status).ExecuteAsync(context);
}
