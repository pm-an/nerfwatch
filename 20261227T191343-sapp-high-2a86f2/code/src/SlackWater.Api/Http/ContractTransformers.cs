using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace SlackWater.Api.Http;

internal static class ContractTransformers
{
    /// <summary>Keeps the description equal to the contract in web/openapi.json, from which the board generates its types.</summary>
    public static OpenApiOptions FollowContract(this OpenApiOptions options) => options
        .AddDocumentTransformer(DescribeApplication)
        .AddSchemaTransformer(DescribeTime);

    private static Task DescribeApplication(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        document.Info = new OpenApiInfo { Title = "Slack Water", Version = "1" };
        document.Servers = null;
        return Task.CompletedTask;
    }

    // A type with its own converter is described without a type, so times need theirs back.
    private static Task DescribeTime(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        var type = context.JsonTypeInfo.Type;
        if (type == typeof(DateTimeOffset) || (type == typeof(DateTimeOffset?) && context.ParameterDescription is not null))
        {
            schema.Type = JsonSchemaType.String;
        }
        else if (type == typeof(DateTimeOffset?))
        {
            schema.Type = JsonSchemaType.String | JsonSchemaType.Null;
        }

        return Task.CompletedTask;
    }
}
