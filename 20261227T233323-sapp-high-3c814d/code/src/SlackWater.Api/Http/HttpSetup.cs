using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Diagnostics;
using SlackWater.Infrastructure;

namespace SlackWater.Api.Http;

public static class HttpSetup
{
    public static IServiceCollection AddHttp(this IServiceCollection services)
    {
        services.AddProblemDetails();
        services.AddControllers().AddJsonOptions(options =>
        {
            options.JsonSerializerOptions.NumberHandling = JsonNumberHandling.Strict;
            options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
            options.JsonSerializerOptions.Converters.Add(new UtcJsonConverter());
        });
        return services;
    }

    /// <summary>Every answer above 399 is a problem document, whatever the client says it accepts.</summary>
    public static void UseProblemDocuments(this IApplicationBuilder app)
    {
        app.UseExceptionHandler(new ExceptionHandlerOptions
        {
            StatusCodeSelector = exception => exception is BadHttpRequestException bad
                ? bad.StatusCode
                : StatusCodes.Status500InternalServerError,
        });
        app.UseStatusCodePages(context =>
            Results.Problem(statusCode: context.HttpContext.Response.StatusCode).ExecuteAsync(context.HttpContext));
    }

    public static void MapHealth(this IEndpointRouteBuilder app) =>
        app.MapGet(ApiRoutes.Health, async (SlackWaterDbContext db, CancellationToken cancellationToken) =>
            await db.Database.CanConnectAsync(cancellationToken)
                ? Results.Ok()
                : Results.Problem(statusCode: StatusCodes.Status503ServiceUnavailable));
}
