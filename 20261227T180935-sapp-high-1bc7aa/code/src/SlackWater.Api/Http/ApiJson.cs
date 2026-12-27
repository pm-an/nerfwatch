using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace SlackWater.Api.Http;

internal static class ApiJson
{
    public static void Configure(JsonSerializerOptions options)
    {
        options.NumberHandling = JsonNumberHandling.Strict;
        options.RespectNullableAnnotations = true;
        options.RespectRequiredConstructorParameters = true;
        options.Converters.Add(new JsonStringEnumConverter());
        options.Converters.Add(new UtcDateTimeOffsetConverter());
    }

    /// <summary>The generator cannot see through our own converter, so it does not know that times are strings.</summary>
    public static Task DescribeTimesAsync(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        var type = context.JsonTypeInfo.Type;
        schema.Type ??= type == typeof(DateTimeOffset) ? JsonSchemaType.String
            : type == typeof(DateTimeOffset?) ? JsonSchemaType.String | JsonSchemaType.Null
            : null;
        return Task.CompletedTask;
    }
}
