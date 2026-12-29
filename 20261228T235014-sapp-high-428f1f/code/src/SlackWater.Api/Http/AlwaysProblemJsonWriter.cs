using System.Net.Mime;

namespace SlackWater.Api.Http;

/// <summary>Writes a problem document whatever the request says it accepts; the built-in writers then send plain text.</summary>
internal sealed class AlwaysProblemJsonWriter : IProblemDetailsWriter
{
    public bool CanWrite(ProblemDetailsContext context) => true;

    public async ValueTask WriteAsync(ProblemDetailsContext context)
    {
        var response = context.HttpContext.Response;
        var problem = ProblemAnswers.WithStatus(response.StatusCode, context.ProblemDetails);
        await response.WriteAsJsonAsync(
            problem, problem.GetType(), options: null, MediaTypeNames.Application.ProblemJson, context.HttpContext.RequestAborted);
    }
}
