using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace SlackWater.Api.Http;

internal sealed class IsoTimeModelBinder : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var name = bindingContext.ModelName;
        if (IsoTime.TryParse(bindingContext.ValueProvider.GetValue(name).FirstValue, out var time))
        {
            bindingContext.Result = ModelBindingResult.Success(time);
        }
        else
        {
            bindingContext.ModelState.TryAddModelError(name, HttpTexts.NoTime);
        }

        return Task.CompletedTask;
    }
}
