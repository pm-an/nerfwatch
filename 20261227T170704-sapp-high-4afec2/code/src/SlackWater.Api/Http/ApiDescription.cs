using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace SlackWater.Api.Http;

internal static class ApiDescription
{
    private const string DateTimeFormat = "date-time";

    public static void DescribeSlackWater(this OpenApiOptions options)
    {
        options.AddDocumentTransformer((document, _, _) =>
        {
            document.Info = new OpenApiInfo { Title = ApiTexts.Title, Version = ApiTexts.Version };
            return Task.CompletedTask;
        });
        options.AddSchemaTransformer((schema, context, _) =>
        {
            // The converter of this API hides from the generator that a time is text.
            var type = context.JsonTypeInfo.Type;
            if (type == typeof(DateTimeOffset) || type == typeof(DateTimeOffset?))
            {
                schema.Type = type == typeof(DateTimeOffset) ? JsonSchemaType.String : JsonSchemaType.String | JsonSchemaType.Null;
                schema.Format = DateTimeFormat;
            }

            return Task.CompletedTask;
        });
    }
}
