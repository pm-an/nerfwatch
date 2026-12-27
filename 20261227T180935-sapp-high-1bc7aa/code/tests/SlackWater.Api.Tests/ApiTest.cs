namespace SlackWater.Api.Tests;

/// <summary>Gives every test an API with only the seed in its database.</summary>
public abstract class ApiTest
{
    private protected SlackWaterApi Api { get; private set; } = null!;

    private protected static string[] Texts(params string[] texts) => texts;

    [SetUp]
    public void StartApi() => Api = new SlackWaterApi();

    [TearDown]
    public async Task StopApi() => await Api.DisposeAsync();
}
