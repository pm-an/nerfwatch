using Microsoft.AspNetCore.WebUtilities;

namespace SlackWater.Api.Http;

/// <summary>Writes a problem document whatever the request says it accepts.</summary>
internal sealed class JsonProblemWriter : IProblemDetailsWriter
{
    public bool CanWrite(ProblemDetailsContext context) => true;

    public ValueTask WriteAsync(ProblemDetailsContext context)
    {
        var response = context.HttpContext.Response;
        var problem = context.ProblemDetails;
        problem.Status = response.StatusCode;
        problem.Title ??= ReasonPhrases.GetReasonPhrase(response.StatusCode);
        return new ValueTask(response.WriteAsJsonAsync(
            problem, options: null, "application/problem+json", context.HttpContext.RequestAborted));
    }
}
