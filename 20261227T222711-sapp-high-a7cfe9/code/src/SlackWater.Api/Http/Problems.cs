namespace SlackWater.Api.Http;

internal static class Problems
{
    /// <summary>Gives an answer that has only a status a problem document, whatever the client accepts.</summary>
    public static Task WriteAsync(HttpContext context) =>
        Results.Problem(statusCode: context.Response.StatusCode).ExecuteAsync(context);
}
