using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace SlackWater.Api.Http;

internal sealed class UtcTimeModelBinder : IModelBinder
{
    private const string NotATime = "The value is not an ISO 8601 time.";

    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var text = bindingContext.ValueProvider.GetValue(bindingContext.ModelName).FirstValue;
        if (UtcTime.TryParse(text, out var time))
        {
            bindingContext.Result = ModelBindingResult.Success(time);
        }
        else
        {
            bindingContext.ModelState.AddModelError(bindingContext.ModelName, NotATime);
        }

        return Task.CompletedTask;
    }
}

internal sealed class UtcTimeModelBinderProvider : IModelBinderProvider
{
    private readonly UtcTimeModelBinder _binder = new();

    public IModelBinder? GetBinder(ModelBinderProviderContext context) =>
        context.Metadata.ModelType == typeof(DateTimeOffset) ? _binder : null;
}
