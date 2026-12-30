using System.Text.Json.Serialization;

namespace SlackWater.Api.Http;

internal static class HttpSetup
{
    public static IServiceCollection AddHttp(this IServiceCollection services)
    {
        // Registered first, so that it also answers requests whose Accept header the default writer would turn away.
        services.AddSingleton<IProblemDetailsWriter, AlwaysProblemWriter>();
        services.AddProblemDetails();
        services
            .AddControllers()
            .AddJsonOptions(options =>
            {
                var json = options.JsonSerializerOptions;
                json.Converters.Add(new UtcDateTimeOffsetConverter());
                json.Converters.Add(new JsonStringEnumConverter());
                json.NumberHandling = JsonNumberHandling.Strict;
                json.RespectNullableAnnotations = true;
                json.RespectRequiredConstructorParameters = true;
                options.AllowInputFormatterExceptionMessages = false;
            });
        return services;
    }

    public static void UseProblemResponses(this IApplicationBuilder app)
    {
        app.UseExceptionHandler(new ExceptionHandlerOptions
        {
            StatusCodeSelector = exception => exception is BadHttpRequestException bad
                ? bad.StatusCode
                : StatusCodes.Status500InternalServerError,
        });
        app.UseStatusCodePages();
    }
}
