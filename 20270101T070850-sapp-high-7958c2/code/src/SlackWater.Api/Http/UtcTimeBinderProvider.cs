using Microsoft.AspNetCore.Mvc.ModelBinding;
using SlackWater.Application.Common;

namespace SlackWater.Api.Http;

/// <summary>Reads times in an address by the same rules as times in a body.</summary>
internal sealed class UtcTimeBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context) =>
        context.Metadata.UnderlyingOrModelType == typeof(DateTimeOffset) ? new UtcTimeBinder() : null;

    private sealed class UtcTimeBinder : IModelBinder
    {
        private const string NotATime = "The value is not an ISO 8601 time.";

        public Task BindModelAsync(ModelBindingContext bindingContext)
        {
            var value = bindingContext.ValueProvider.GetValue(bindingContext.ModelName);
            if (value == ValueProviderResult.None)
            {
                return Task.CompletedTask;
            }

            if (UtcTime.TryParse(value.FirstValue, out var time))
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
}
