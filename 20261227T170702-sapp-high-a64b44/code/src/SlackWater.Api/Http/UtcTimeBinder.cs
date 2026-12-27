using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace SlackWater.Api.Http;

/// <summary>Reads times in the address in the same way as times in a body.</summary>
internal sealed class UtcTimeBinder : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var text = bindingContext.ValueProvider.GetValue(bindingContext.ModelName).FirstValue;
        if (string.IsNullOrEmpty(text))
        {
            return Task.CompletedTask;
        }

        if (UtcTime.TryParse(text, out var time))
        {
            bindingContext.Result = ModelBindingResult.Success(time);
        }
        else
        {
            bindingContext.ModelState.AddModelError(bindingContext.ModelName, "The value is not an ISO 8601 time.");
        }

        return Task.CompletedTask;
    }
}

internal sealed class UtcTimeBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context) =>
        context.Metadata.UnderlyingOrModelType == typeof(DateTimeOffset) ? new UtcTimeBinder() : null;
}
