using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace SlackWater.Api.Http;

/// <summary>Writes every error as a problem document, also for a client that asks for another type.</summary>
internal sealed class ProblemWriter : IProblemDetailsWriter
{
    private const string ProblemJson = "application/problem+json";

    public bool CanWrite(ProblemDetailsContext context) => true;

    public async ValueTask WriteAsync(ProblemDetailsContext context) =>
        await context.HttpContext.Response.WriteAsJsonAsync(
            context.ProblemDetails,
            context.ProblemDetails.GetType(),
            JsonSerializerOptions.Web,
            ProblemJson,
            context.HttpContext.RequestAborted);
}
