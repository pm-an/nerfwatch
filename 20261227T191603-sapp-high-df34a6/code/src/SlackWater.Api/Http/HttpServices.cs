using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Diagnostics;

namespace SlackWater.Api.Http;

internal static class HttpServices
{
    public static IServiceCollection AddHttp(this IServiceCollection services)
    {
        services.AddSingleton<IProblemDetailsWriter, ProblemWriter>();
        services.AddProblemDetails();
        services.Configure<ExceptionHandlerOptions>(options => options.StatusCodeSelector = StatusFor);
        services.AddControllers(options => options.ModelBinderProviders.Insert(0, new UtcTimeBinderProvider()))
            .AddJsonOptions(options =>
            {
                Configure(options.JsonSerializerOptions);
                options.JsonSerializerOptions.Converters.Add(new UtcTimeJsonConverter());
            });

        // The description of the API uses these options. It cannot look inside a converter for times.
        services.ConfigureHttpJsonOptions(options => Configure(options.SerializerOptions));
        return services.AddOpenApi();
    }

    private static void Configure(JsonSerializerOptions json)
    {
        json.NumberHandling = JsonNumberHandling.Strict;
        json.RespectNullableAnnotations = true;
        json.RespectRequiredConstructorParameters = true;
        json.Converters.Add(new JsonStringEnumConverter());
    }

    private static int StatusFor(Exception exception) =>
        exception is BadHttpRequestException badRequest ? badRequest.StatusCode : StatusCodes.Status500InternalServerError;
}
