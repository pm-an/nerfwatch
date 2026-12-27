using System.Text.Json.Serialization;

namespace SlackWater.Api.Http;

internal static class HttpSetup
{
    public static IServiceCollection AddApiControllers(this IServiceCollection services)
    {
        services.AddProblemDetails();
        services.AddControllers().AddJsonOptions(options =>
        {
            // The parser's own messages name internal types.
            options.AllowInputFormatterExceptionMessages = false;
            var json = options.JsonSerializerOptions;
            json.NumberHandling = JsonNumberHandling.Strict;
            json.RespectNullableAnnotations = true;
            json.RespectRequiredConstructorParameters = true;
            json.Converters.Add(new IsoTime());
            json.Converters.Add(new JsonStringEnumConverter());
        });
        return services;
    }

    /// <summary>Gives every error answer without a body of its own a problem document.</summary>
    public static void UseProblemDocuments(this WebApplication app)
    {
        app.UseExceptionHandler(new ExceptionHandlerOptions
        {
            ExceptionHandler = context => Results.Problem(statusCode: context.Response.StatusCode).ExecuteAsync(context),
            StatusCodeSelector = exception =>
                exception is BadHttpRequestException bad ? bad.StatusCode : StatusCodes.Status500InternalServerError,
        });
        app.UseStatusCodePages(pages =>
            Results.Problem(statusCode: pages.HttpContext.Response.StatusCode).ExecuteAsync(pages.HttpContext));
    }
}
