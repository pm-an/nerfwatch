using System.Net.Mime;

namespace SlackWater.Api.Http;

/// <summary>Writes problem documents for every client. The built-in writer stays silent when the client did not ask for JSON.</summary>
internal sealed class ProblemWriter : IProblemDetailsWriter
{
    public bool CanWrite(ProblemDetailsContext context) => true;

    public ValueTask WriteAsync(ProblemDetailsContext context)
    {
        var problem = context.ProblemDetails;
        problem.Status ??= context.HttpContext.Response.StatusCode;
        problem.Title ??= Microsoft.AspNetCore.WebUtilities.ReasonPhrases.GetReasonPhrase(problem.Status.Value);
        return new ValueTask(context.HttpContext.Response.WriteAsJsonAsync(
            problem, options: null, MediaTypeNames.Application.ProblemJson, context.HttpContext.RequestAborted));
    }
}
