using System.Text;
using Microsoft.AspNetCore.Diagnostics;

namespace SlackWater.Api.Http;

internal static class ProblemResponses
{
    /// <summary>Gives every answer above 399 a problem document, also those no controller wrote.</summary>
    public static void UseProblemResponses(this IApplicationBuilder app)
    {
        app.UseExceptionHandler(handler => handler.Run(context =>
        {
            var status = StatusOf(context.Features.Get<IExceptionHandlerFeature>()?.Error);
            return Results.Problem(statusCode: status).ExecuteAsync(context);
        }));
        app.UseStatusCodePages(context =>
            Results.Problem(statusCode: context.HttpContext.Response.StatusCode).ExecuteAsync(context.HttpContext));
    }

    private static int StatusOf(Exception? error) => error switch
    {
        BadHttpRequestException bad => bad.StatusCode,
        // A body that is not in the character set it claims to be.
        DecoderFallbackException => StatusCodes.Status400BadRequest,
        _ => StatusCodes.Status500InternalServerError,
    };
}
