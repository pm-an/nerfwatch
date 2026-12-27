namespace SlackWater.Api.Http;

internal static class Problems
{
    /// <summary>Writes a problem document for the status that the response already has.</summary>
    public static Task WriteAsync(HttpContext context) =>
        Results.Problem(statusCode: context.Response.StatusCode).ExecuteAsync(context);
}
