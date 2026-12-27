using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace SlackWater.Api.Http;

/// <summary>Binds a time from the address. A missing one is as invalid as a wrong one.</summary>
internal sealed class IsoTimeModelBinder : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var text = bindingContext.ValueProvider.GetValue(bindingContext.ModelName).FirstValue;
        if (IsoTime.TryParse(text, out var time))
        {
            bindingContext.Result = ModelBindingResult.Success(time);
        }
        else
        {
            bindingContext.ModelState.TryAddModelError(bindingContext.ModelName, ErrorTexts.NotATime);
        }

        return Task.CompletedTask;
    }
}
