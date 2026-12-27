using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace SlackWater.Api.Http;

internal sealed class UtcTimeBinderProvider : IModelBinderProvider
{
    private static readonly UtcTimeBinder Binder = new();

    public IModelBinder? GetBinder(ModelBinderProviderContext context) =>
        context.Metadata.UnderlyingOrModelType == typeof(DateTimeOffset) ? Binder : null;
}
