using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace SlackWater.Api.Http;

/// <summary>Describes times as text, which the generator cannot see through <see cref="UtcTimeJsonConverter"/>.</summary>
internal sealed class TimeSchemaTransformer : IOpenApiSchemaTransformer
{
    public Task TransformAsync(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        var type = context.JsonTypeInfo.Type;
        if (type == typeof(DateTimeOffset) || type == typeof(DateTimeOffset?))
        {
            // An optional parameter is left out of the address, never null.
            var mayBeNull = type == typeof(DateTimeOffset?) && context.ParameterDescription is null;
            schema.Type = mayBeNull ? JsonSchemaType.String | JsonSchemaType.Null : JsonSchemaType.String;
        }

        return Task.CompletedTask;
    }
}
