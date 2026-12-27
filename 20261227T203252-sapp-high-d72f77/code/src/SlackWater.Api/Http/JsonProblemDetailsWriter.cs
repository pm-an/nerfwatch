using Microsoft.AspNetCore.WebUtilities;

namespace SlackWater.Api.Http;

/// <summary>Writes a problem document whatever the request says it accepts.</summary>
internal sealed class JsonProblemDetailsWriter : IProblemDetailsWriter
{
    private const string ContentType = "application/problem+json";

    public bool CanWrite(ProblemDetailsContext context) => true;

    public ValueTask WriteAsync(ProblemDetailsContext context)
    {
        var problem = context.ProblemDetails;
        problem.Status ??= context.HttpContext.Response.StatusCode;
        problem.Title ??= ReasonPhrases.GetReasonPhrase(problem.Status.Value);
        return new ValueTask(context.HttpContext.Response.WriteAsJsonAsync(
            problem, options: null, ContentType, context.HttpContext.RequestAborted));
    }
}
