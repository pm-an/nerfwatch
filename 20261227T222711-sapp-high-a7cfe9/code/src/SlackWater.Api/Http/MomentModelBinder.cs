using Microsoft.AspNetCore.Mvc.ModelBinding;
using SlackWater.Application.Common;

namespace SlackWater.Api.Http;

/// <summary>Reads times in a query string the way they are read in a body.</summary>
internal sealed class MomentModelBinder : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var value = bindingContext.ValueProvider.GetValue(bindingContext.ModelName).FirstValue;
        if (Moment.TryParse(value, out var moment))
        {
            bindingContext.Result = ModelBindingResult.Success(moment);
        }
        else if (value is not null)
        {
            bindingContext.ModelState.TryAddModelError(bindingContext.ModelName, ErrorTexts.NotATime);
        }

        return Task.CompletedTask;
    }
}

internal sealed class MomentModelBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context) =>
        context.Metadata.UnderlyingOrModelType == typeof(DateTimeOffset) && context.Metadata.BindingSource != BindingSource.Body
            ? new MomentModelBinder()
            : null;
}
