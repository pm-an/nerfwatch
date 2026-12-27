using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Options;

namespace SlackWater.Api.Http;

/// <summary>Reads times in an address the same way as times in a body.</summary>
internal sealed class UtcTimeBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context) =>
        context.Metadata.ModelType == typeof(DateTimeOffset) ? new UtcTimeBinder() : null;

    private sealed class UtcTimeBinder : IModelBinder
    {
        public Task BindModelAsync(ModelBindingContext bindingContext)
        {
            var text = bindingContext.ValueProvider.GetValue(bindingContext.ModelName).FirstValue;
            var json = bindingContext.HttpContext.RequestServices.GetRequiredService<IOptions<JsonOptions>>().Value;
            try
            {
                var time = JsonSerializer.Deserialize<DateTimeOffset>(
                    JsonSerializer.Serialize(text), json.JsonSerializerOptions);
                bindingContext.Result = ModelBindingResult.Success(time);
            }
            catch (JsonException)
            {
                bindingContext.ModelState.TryAddModelError(bindingContext.FieldName, HttpTexts.NotATime);
            }

            return Task.CompletedTask;
        }
    }
}
