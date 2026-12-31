using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace SlackWater.Api.Http;

internal sealed class UtcTimeModelBinder : IModelBinder, IModelBinderProvider
{
    private const string NotATime = "The value is not an ISO 8601 time.";

    public IModelBinder? GetBinder(ModelBinderProviderContext context) =>
        context.Metadata.UnderlyingOrModelType == typeof(DateTimeOffset) ? this : null;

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
            bindingContext.ModelState.TryAddModelError(bindingContext.ModelName, NotATime);
        }

        return Task.CompletedTask;
    }
}
