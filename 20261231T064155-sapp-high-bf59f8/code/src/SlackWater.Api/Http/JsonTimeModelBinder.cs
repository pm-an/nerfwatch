using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Binders;
using Microsoft.Extensions.Options;

namespace SlackWater.Api.Http;

/// <summary>Reads a time in the query the same way as one in a body.</summary>
internal sealed class JsonTimeModelBinder(IOptions<JsonOptions> json) : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var text = bindingContext.ValueProvider.GetValue(bindingContext.ModelName).FirstValue;
        if (text is null)
        {
            return Task.CompletedTask;
        }

        try
        {
            var time = JsonValue.Create(text).Deserialize<DateTimeOffset>(json.Value.JsonSerializerOptions);
            bindingContext.Result = ModelBindingResult.Success(time);
        }
        catch (JsonException)
        {
            bindingContext.ModelState.TryAddModelError(bindingContext.ModelName, UtcDateTimeOffsetConverter.NotATime);
        }

        return Task.CompletedTask;
    }
}

internal sealed class TimeModelBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context) => context.Metadata.UnderlyingOrModelType == typeof(DateTimeOffset)
        && context.BindingInfo.BindingSource == BindingSource.Query
            ? new BinderTypeModelBinder(typeof(JsonTimeModelBinder))
            : null;
}
