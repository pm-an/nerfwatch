using Microsoft.AspNetCore.Mvc;
using SlackWater.Application.Results;

namespace SlackWater.Api.Http;

internal static class Problems
{
    private const string ViolationsKey = "violations";

    public static ActionResult<T> ToActionResult<T>(this ControllerBase controller, Result<T> result, int status = StatusCodes.Status200OK)
        where T : class =>
        result.Failure is { } failure ? controller.ToProblem(failure) : controller.StatusCode(status, result.Value);

    private static ActionResult ToProblem(this ControllerBase controller, Failure failure)
    {
        if (failure.Kind == FailureKind.Invalid)
        {
            return controller.BadRequest(new ValidationProblemDetails(failure.Errors)
            {
                Status = StatusCodes.Status400BadRequest,
                Detail = failure.Message,
            });
        }

        var status = failure.Kind switch
        {
            FailureKind.NotFound => StatusCodes.Status404NotFound,
            FailureKind.Conflict => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status422UnprocessableEntity,
        };
        var problem = controller.ProblemDetailsFactory.CreateProblemDetails(controller.HttpContext, status, detail: failure.Message);
        if (failure.Violations.Count > 0)
        {
            problem.Extensions[ViolationsKey] = failure.Violations;
        }

        return new ObjectResult(problem) { StatusCode = status };
    }

    /// <summary>Gives every error answer that has no body of its own a problem document.</summary>
    public static void UseProblemDocuments(this IApplicationBuilder app)
    {
        app.UseExceptionHandler(failed => failed.Run(context =>
        {
            // Kestrel reports a request it cannot read, such as one that is too large, as an exception.
            var status = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>()?.Error
                is BadHttpRequestException bad ? bad.StatusCode : StatusCodes.Status500InternalServerError;
            context.Response.StatusCode = status;
            return Results.Problem(statusCode: status).ExecuteAsync(context);
        }));
        app.UseStatusCodePages(pages =>
            Results.Problem(statusCode: pages.HttpContext.Response.StatusCode).ExecuteAsync(pages.HttpContext));
    }
}
