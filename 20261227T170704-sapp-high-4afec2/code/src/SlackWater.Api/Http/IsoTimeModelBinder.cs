using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Binders;

namespace SlackWater.Api.Http;

internal sealed class IsoTimeModelBinder : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        if (IsoTime.TryParse(bindingContext.ValueProvider.GetValue(bindingContext.ModelName).FirstValue, out var moment))
        {
            bindingContext.Result = ModelBindingResult.Success(moment);
        }
        else
        {
            bindingContext.ModelState.TryAddModelError(bindingContext.ModelName, ApiTexts.TimeFormat);
        }

        return Task.CompletedTask;
    }
}

internal sealed class IsoTimeModelBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context) =>
        context.Metadata.ModelType == typeof(DateTimeOffset) ? new BinderTypeModelBinder(typeof(IsoTimeModelBinder)) : null;
}
