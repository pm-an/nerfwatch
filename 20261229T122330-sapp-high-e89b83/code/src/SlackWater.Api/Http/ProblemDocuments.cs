using System.Text;
using Microsoft.AspNetCore.Diagnostics;

namespace SlackWater.Api.Http;

/// <summary>Gives every failure outside the controllers a problem document, whatever the client accepts.</summary>
internal static class ProblemDocuments
{
    public static void UseProblemDocuments(this WebApplication app)
    {
        app.UseExceptionHandler(handler => handler.Run(context =>
        {
            var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;
            return WriteAsync(context, StatusOf(exception));
        }));
        app.UseStatusCodePages(pages => WriteAsync(pages.HttpContext, pages.HttpContext.Response.StatusCode));
    }

    /// <summary>Two exceptions mean that the request could not be read: its body is too large, or not in its own encoding.</summary>
    private static int StatusOf(Exception? exception) => exception switch
    {
        BadHttpRequestException unreadable => unreadable.StatusCode,
        DecoderFallbackException => StatusCodes.Status400BadRequest,
        _ => StatusCodes.Status500InternalServerError,
    };

    private static Task WriteAsync(HttpContext context, int status) => Results.Problem(statusCode: status).ExecuteAsync(context);
}
