using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Diagnostics;

namespace SlackWater.Api.Http;

internal static class ApiSetup
{
    public static IServiceCollection AddApi(this IServiceCollection services)
    {
        // Registered before the default writer, so that it wins.
        services.AddSingleton<IProblemDetailsWriter, JsonProblemDetailsWriter>();
        services.AddProblemDetails();
        services.AddControllers().AddJsonOptions(options =>
        {
            var json = options.JsonSerializerOptions;
            json.Converters.Add(new UtcTimeConverter());
            json.Converters.Add(new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false));
            json.NumberHandling = JsonNumberHandling.Strict;
            json.RespectNullableAnnotations = true;
            json.RespectRequiredConstructorParameters = true;
        });
        return services;
    }

    public static void UseProblemDetailsForErrors(this IApplicationBuilder app)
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
