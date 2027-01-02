using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.WebUtilities;

namespace SlackWater.Api.Http;

/// <summary>Writes a problem document whatever the client accepts. The default writer leaves the body empty for some clients.</summary>
internal sealed class ProblemWriter : IProblemDetailsWriter
{
    private const string ContentType = "application/problem+json";

    public bool CanWrite(ProblemDetailsContext context) => true;

    public async ValueTask WriteAsync(ProblemDetailsContext context)
    {
        var problem = context.ProblemDetails;
        problem.Status ??= context.HttpContext.Response.StatusCode;
        problem.Title ??= ReasonPhrases.GetReasonPhrase(problem.Status.Value);
        JsonHttpResult<object> body = TypedResults.Json<object>(problem, contentType: ContentType, statusCode: problem.Status);
        await body.ExecuteAsync(context.HttpContext);
    }
}
