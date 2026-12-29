using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;

namespace SlackWater.Api;

internal static class HttpApiServices
{
    public static IServiceCollection AddHttpApi(this IServiceCollection services)
    {
        // The first writer that accepts a request writes the problem, so ours has to come before the built-in ones.
        services.AddSingleton<IProblemDetailsWriter, AlwaysProblemJsonWriter>();
        services.AddProblemDetails();
        services.AddControllers(options => options.ModelBinderProviders.Insert(0, new UtcTimeModelBinderProvider()))
            .AddJsonOptions(options => Configure(options.JsonSerializerOptions));
        services.ConfigureHttpJsonOptions(options => Configure(options.SerializerOptions));
        services.Configure<ApiBehaviorOptions>(options => options.SuppressMapClientErrors = true);
        return services;
    }

    private static void Configure(JsonSerializerOptions options)
    {
        options.NumberHandling = JsonNumberHandling.Strict;
        options.RespectNullableAnnotations = true;
        options.RespectRequiredConstructorParameters = true;
        options.Converters.Add(new UtcTimeJsonConverter());
        options.Converters.Add(new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false));
    }
}
