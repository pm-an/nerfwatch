using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Diagnostics;

namespace SlackWater.Api.Http;

internal static class HttpApi
{
    public static IServiceCollection AddHttpApi(this IServiceCollection services)
    {
        services.AddProblemDetails();
        services.AddOpenApi();

        // The OpenAPI document is made from these options. It does not know the time converter, which keeps the ISO format.
        services.ConfigureHttpJsonOptions(options => ConfigureJson(options.SerializerOptions));
        services
            .AddControllers(options => options.ModelBinderProviders.Insert(0, new UtcTimeModelBinderProvider()))
            .AddJsonOptions(options =>
            {
                ConfigureJson(options.JsonSerializerOptions);
                options.JsonSerializerOptions.Converters.Add(new UtcTimeJsonConverter());
            });
        return services;
    }

    private static void ConfigureJson(JsonSerializerOptions json)
    {
        json.RespectRequiredConstructorParameters = true;
        json.RespectNullableAnnotations = true;
        json.NumberHandling = JsonNumberHandling.Strict;
        json.Converters.Add(new JsonStringEnumConverter());
    }

    /// <summary>
    /// Turns every error without a body into a problem document. The results are executed directly because the
    /// default services answer in plain text when a client does not say that it accepts JSON.
    /// </summary>
    public static void UseProblemResponses(this WebApplication app)
    {
        app.UseExceptionHandler(errors => errors.Run(context =>
        {
            var error = context.Features.Get<IExceptionHandlerFeature>()?.Error;
            var status = error is BadHttpRequestException badRequest ? badRequest.StatusCode : StatusCodes.Status500InternalServerError;
            return Results.Problem(statusCode: status).ExecuteAsync(context);
        }));
        app.UseStatusCodePages(context =>
            Results.Problem(statusCode: context.HttpContext.Response.StatusCode).ExecuteAsync(context.HttpContext));
    }
}
