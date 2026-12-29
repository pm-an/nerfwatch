using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using SlackWater.Api.Http;

namespace SlackWater.Api;

internal static class DependencyInjection
{
    public static IServiceCollection AddHarbourApi(this IServiceCollection services)
    {
        services
            .AddControllers(options => options.ModelBinderProviders.Insert(0, new UtcTimeBinderProvider()))
            .AddJsonOptions(options => Configure(options.JsonSerializerOptions));
        services.ConfigureHttpJsonOptions(options => Configure(options.SerializerOptions));
        services.AddOpenApi(options => options.AddSchemaTransformer(DescribeTime));
        return services;
    }

    /// <summary>
    /// A type with a converter of its own has no JSON type in the generated document. A parameter in the address can be
    /// absent, but never null.
    /// </summary>
    private static Task DescribeTime(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        var type = context.JsonTypeInfo.Type;
        if (type == typeof(DateTimeOffset) || type == typeof(DateTimeOffset?))
        {
            var canBeNull = type == typeof(DateTimeOffset?) && context.ParameterDescription is null;
            schema.Type = canBeNull ? JsonSchemaType.String | JsonSchemaType.Null : JsonSchemaType.String;
        }

        return Task.CompletedTask;
    }

    /// <summary>Makes the types say what a request must contain: what is missing, null or of another type is refused.</summary>
    private static void Configure(JsonSerializerOptions options)
    {
        options.RespectRequiredConstructorParameters = true;
        options.RespectNullableAnnotations = true;
        options.NumberHandling = JsonNumberHandling.Strict;
        options.Converters.Add(new JsonStringEnumConverter());
        options.Converters.Add(new UtcTimeConverter());
    }
}
