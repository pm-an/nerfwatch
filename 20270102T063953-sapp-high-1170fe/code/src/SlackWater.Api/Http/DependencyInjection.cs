using System.Text.Json;
using System.Text.Json.Serialization;

namespace SlackWater.Api.Http;

internal static class DependencyInjection
{
    public static IServiceCollection AddHttp(this IServiceCollection services)
    {
        services.AddSingleton<IProblemDetailsWriter, ProblemWriter>();
        services.AddProblemDetails();
        services.Configure<ExceptionHandlerOptions>(options => options.StatusCodeSelector = exception =>
            exception is BadHttpRequestException refused ? refused.StatusCode : StatusCodes.Status500InternalServerError);

        // The OpenAPI document follows the minimal API options, the answers follow the controller options.
        services.ConfigureHttpJsonOptions(options => Configure(options.SerializerOptions));
        services.AddControllers().AddJsonOptions(options =>
        {
            Configure(options.JsonSerializerOptions);
            options.JsonSerializerOptions.Converters.Add(new UtcTime.Converter());
        });
        services.AddOpenApi();
        return services;
    }

    private static void Configure(JsonSerializerOptions options)
    {
        options.NumberHandling = JsonNumberHandling.Strict;
        options.RespectNullableAnnotations = true;
        options.RespectRequiredConstructorParameters = true;
        options.Converters.Add(new JsonStringEnumConverter());
    }
}
