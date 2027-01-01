namespace SlackWater.Api.Http;

/// <summary>Writes a problem document for every error. The built-in writers skip a client that does not accept JSON.</summary>
internal sealed class AnyClientProblemWriter : IProblemDetailsWriter
{
    private const string ContentType = "application/problem+json";

    public bool CanWrite(ProblemDetailsContext context) => true;

    public async ValueTask WriteAsync(ProblemDetailsContext context)
    {
        var response = context.HttpContext.Response;
        var problem = context.ProblemDetails;
        problem.Status ??= response.StatusCode;
        problem.Title ??= Microsoft.AspNetCore.WebUtilities.ReasonPhrases.GetReasonPhrase(response.StatusCode);
        await response.WriteAsJsonAsync(problem, options: null, ContentType, context.HttpContext.RequestAborted);
    }
}
