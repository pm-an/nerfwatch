using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace SlackWater.Api.Http;

/// <summary>Reads times in the address the same way as times in a body.</summary>
internal sealed class UtcTimeModelBinder : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var name = bindingContext.ModelName;
        var sent = bindingContext.ValueProvider.GetValue(name);
        if (sent.FirstValue is not { } text)
        {
            return Task.CompletedTask;
        }

        if (UtcTime.TryParse(text, out var time))
        {
            bindingContext.Result = ModelBindingResult.Success(time);
        }
        else
        {
            bindingContext.ModelState.TryAddModelError(name, ApiTexts.BadTime);
        }

        return Task.CompletedTask;
    }
}

internal sealed class UtcTimeModelBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context) =>
        context.Metadata.UnderlyingOrModelType == typeof(DateTimeOffset) ? new UtcTimeModelBinder() : null;
}
