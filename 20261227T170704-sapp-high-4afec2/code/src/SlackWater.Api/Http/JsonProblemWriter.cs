using System.Net.Mime;
using Microsoft.AspNetCore.WebUtilities;

namespace SlackWater.Api.Http;

/// <summary>Writes a problem document whatever the client accepts. The writers of the framework stay silent for some clients.</summary>
internal sealed class JsonProblemWriter : IProblemDetailsWriter
{
    public bool CanWrite(ProblemDetailsContext context) => true;

    public async ValueTask WriteAsync(ProblemDetailsContext context)
    {
        var response = context.HttpContext.Response;
        context.ProblemDetails.Status ??= response.StatusCode;
        context.ProblemDetails.Title ??= ReasonPhrases.GetReasonPhrase(context.ProblemDetails.Status.Value);
        await response.WriteAsJsonAsync(
            context.ProblemDetails,
            context.ProblemDetails.GetType(),
            options: null,
            MediaTypeNames.Application.ProblemJson,
            context.HttpContext.RequestAborted);
    }
}
