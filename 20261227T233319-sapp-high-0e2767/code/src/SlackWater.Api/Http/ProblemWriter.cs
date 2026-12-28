using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace SlackWater.Api.Http;

/// <summary>Writes every problem as a problem document, also to a client that did not ask for one.</summary>
internal sealed class ProblemWriter : IProblemDetailsWriter
{
    private const string ContentType = "application/problem+json";

    public bool CanWrite(ProblemDetailsContext context) => true;

    public ValueTask WriteAsync(ProblemDetailsContext context)
    {
        var response = context.HttpContext.Response;
        context.ProblemDetails.Status ??= response.StatusCode;
        context.ProblemDetails.Title ??= ReasonPhrases.GetReasonPhrase(response.StatusCode);
        return new ValueTask(response.WriteAsJsonAsync<ProblemDetails>(
            context.ProblemDetails,
            options: null,
            ContentType,
            context.HttpContext.RequestAborted));
    }
}
