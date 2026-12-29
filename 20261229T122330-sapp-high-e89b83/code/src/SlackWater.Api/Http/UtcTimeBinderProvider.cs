using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace SlackWater.Api.Http;

internal sealed class UtcTimeBinderProvider : IModelBinderProvider
{
    private static readonly UtcTimeBinder _binder = new();

    public IModelBinder? GetBinder(ModelBinderProviderContext context) =>
        context.Metadata.UnderlyingOrModelType == typeof(DateTimeOffset) ? _binder : null;

    private sealed class UtcTimeBinder : IModelBinder
    {
        public Task BindModelAsync(ModelBindingContext bindingContext)
        {
            var text = bindingContext.ValueProvider.GetValue(bindingContext.ModelName).FirstValue;
            if (UtcTime.TryRead(text, out var time))
            {
                bindingContext.Result = ModelBindingResult.Success(time);
            }
            else if (!string.IsNullOrEmpty(text))
            {
                bindingContext.ModelState.TryAddModelError(bindingContext.ModelName, ProblemTexts.NoTime);
            }

            return Task.CompletedTask;
        }
    }
}
