using Microsoft.AspNetCore.Diagnostics;

namespace SlackWater.Api.Http;

internal static class ErrorAnswers
{
    /// <summary>
    /// Gives every error that no controller answered a problem document. The result writes it whatever the request accepts, which
    /// the built-in middleware does not.
    /// </summary>
    public static WebApplication UseProblemDocuments(this WebApplication app)
    {
        app.UseExceptionHandler(handler => handler.Run(context => WriteProblemAsync(context, StatusOf(context))));
        app.UseStatusCodePages(context => WriteProblemAsync(context.HttpContext, context.HttpContext.Response.StatusCode));
        return app;
    }

    private static Task WriteProblemAsync(HttpContext context, int status) =>
        Results.Problem(statusCode: status).ExecuteAsync(context);

    private static int StatusOf(HttpContext context) =>
        context.Features.Get<IExceptionHandlerFeature>()?.Error is BadHttpRequestException rejected
            ? rejected.StatusCode
            : StatusCodes.Status500InternalServerError;
}
