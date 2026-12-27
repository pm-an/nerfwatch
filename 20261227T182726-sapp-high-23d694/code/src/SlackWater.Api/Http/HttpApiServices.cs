using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Diagnostics;

namespace SlackWater.Api.Http;

internal static class HttpApiServices
{
    private const string Title = "Slack Water";
    private const string Version = "1";

    public static IServiceCollection AddHttpApi(this IServiceCollection services)
    {
        services.AddControllers(options => options.ModelBinderProviders.Insert(0, new UtcTimeBinderProvider()))
            .AddJsonOptions(options =>
            {
                Configure(options.JsonSerializerOptions);
                options.JsonSerializerOptions.Converters.Add(new UtcTimeConverter());
            });

        // Only the OpenAPI document reads these options. With a converter of our own it could not tell that a time is a string.
        services.ConfigureHttpJsonOptions(options => Configure(options.SerializerOptions));
        services.AddProblemDetails();
        services.AddOpenApi(options => options.AddDocumentTransformer((document, _, _) =>
        {
            document.Info = new() { Title = Title, Version = Version };
            document.Servers?.Clear();
            return Task.CompletedTask;
        }));
        return services;
    }

    /// <summary>Gives every answer above 399 a problem document, whatever the request says it accepts.</summary>
    public static void UseProblemsForErrors(this WebApplication app)
    {
        app.UseExceptionHandler(new ExceptionHandlerOptions
        {
            ExceptionHandler = WriteProblemAsync,
            StatusCodeSelector = exception => exception switch
            {
                BadHttpRequestException badRequest => badRequest.StatusCode,

                // The body is not in the encoding that its content type names.
                DecoderFallbackException => StatusCodes.Status400BadRequest,
                _ => StatusCodes.Status500InternalServerError,
            },
        });
        app.UseStatusCodePages(context => WriteProblemAsync(context.HttpContext));
    }

    private static Task WriteProblemAsync(HttpContext context) =>
        Results.Problem(statusCode: context.Response.StatusCode).ExecuteAsync(context);

    private static void Configure(JsonSerializerOptions options)
    {
        options.NumberHandling = JsonNumberHandling.Strict;
        options.RespectNullableAnnotations = true;
        options.RespectRequiredConstructorParameters = true;
        options.Converters.Add(new JsonStringEnumConverter());
    }
}
