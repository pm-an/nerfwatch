using System.Text.Json;
using System.Text.Json.Serialization;

namespace SlackWater.Api.Http;

internal static class HttpServices
{
    private const string ApiTitle = "Slack Water";
    private const string ApiVersion = "1";

    public static IServiceCollection AddHttpApi(this IServiceCollection services)
    {
        services
            .AddControllers(options => options.ModelBinderProviders.Insert(0, new UtcTimeBinderProvider()))
            .AddJsonOptions(options =>
            {
                Configure(options.JsonSerializerOptions);
                options.JsonSerializerOptions.Converters.Add(new UtcTimeConverter());
            });
        return services

            // The API description is made from these options. It could not tell what a converter of our own writes.
            .ConfigureHttpJsonOptions(options => Configure(options.SerializerOptions))
            .AddSingleton<IProblemDetailsWriter, ProblemWriter>()
            .AddProblemDetails()
            .AddOpenApi(options => options.AddDocumentTransformer((document, _, _) =>
            {
                document.Info.Title = ApiTitle;
                document.Info.Version = ApiVersion;
                return Task.CompletedTask;
            }));
    }

    /// <summary>Gives every answer above 399 a problem document, also where no controller was reached.</summary>
    public static void UseProblemDocuments(this WebApplication app)
    {
        app.UseExceptionHandler(new ExceptionHandlerOptions
        {
            StatusCodeSelector = exception =>
                exception is BadHttpRequestException refused ? refused.StatusCode : StatusCodes.Status500InternalServerError,
        });
        app.UseStatusCodePages();
    }

    private static void Configure(JsonSerializerOptions json)
    {
        json.RespectNullableAnnotations = true;
        json.RespectRequiredConstructorParameters = true;
        json.NumberHandling = JsonNumberHandling.Strict;
        json.Converters.Add(new JsonStringEnumConverter());
    }
}
