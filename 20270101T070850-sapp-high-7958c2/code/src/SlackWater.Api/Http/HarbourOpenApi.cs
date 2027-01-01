namespace SlackWater.Api.Http;

internal static class HarbourOpenApi
{
    private const string Title = "Slack Water";
    private const string Version = "1";

    public static IServiceCollection AddHarbourOpenApi(this IServiceCollection services) => services.AddOpenApi(options =>
        options.AddDocumentTransformer((document, _, _) =>
        {
            document.Info.Title = Title;
            document.Info.Version = Version;
            document.Servers?.Clear();
            return Task.CompletedTask;
        }));
}
