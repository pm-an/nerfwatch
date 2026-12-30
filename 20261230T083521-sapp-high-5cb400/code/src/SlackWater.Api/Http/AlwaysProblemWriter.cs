using Microsoft.AspNetCore.Mvc;

namespace SlackWater.Api.Http;

/// <summary>Every error is a problem document, whatever the client says it accepts.</summary>
internal sealed class AlwaysProblemWriter : IProblemDetailsWriter
{
    public bool CanWrite(ProblemDetailsContext context) => true;

    public ValueTask WriteAsync(ProblemDetailsContext context)
    {
        var problem = context.ProblemDetails;
        var status = context.HttpContext.Response.StatusCode;
        problem.Status ??= status;
        problem.Title ??= Microsoft.AspNetCore.WebUtilities.ReasonPhrases.GetReasonPhrase(status);
        return new ValueTask(context.HttpContext.Response.WriteAsJsonAsync<ProblemDetails>(
            problem, options: null, contentType: "application/problem+json", context.HttpContext.RequestAborted));
    }
}
