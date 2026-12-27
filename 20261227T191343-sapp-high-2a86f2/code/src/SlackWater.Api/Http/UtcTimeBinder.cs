using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace SlackWater.Api.Http;

/// <summary>Reads times in a query string by the same rules as times in a body.</summary>
internal sealed class UtcTimeBinder : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var value = bindingContext.ValueProvider.GetValue(bindingContext.ModelName);
        if (value == ValueProviderResult.None)
        {
            return Task.CompletedTask;
        }

        bindingContext.ModelState.SetModelValue(bindingContext.ModelName, value);
        if (UtcTime.TryParse(value.FirstValue, out var time))
        {
            bindingContext.Result = ModelBindingResult.Success(time);
        }
        else
        {
            bindingContext.ModelState.TryAddModelError(bindingContext.ModelName, ApiTexts.InvalidTime);
        }

        return Task.CompletedTask;
    }
}

internal sealed class UtcTimeBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context) =>
        context.Metadata.UnderlyingOrModelType == typeof(DateTimeOffset) ? new UtcTimeBinder() : null;
}
