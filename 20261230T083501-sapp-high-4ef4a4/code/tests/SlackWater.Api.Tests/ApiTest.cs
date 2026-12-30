namespace SlackWater.Api.Tests;

/// <summary>Gives every test an API with only the seed in its database.</summary>
internal abstract class ApiTest
{
    protected HarbourApi Api { get; private set; } = null!;

    [SetUp]
    public async Task StartApiAsync() => Api = await HarbourApi.StartAsync();

    [TearDown]
    public async Task StopApiAsync() => await Api.DisposeAsync();
}
