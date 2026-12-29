namespace SlackWater.Api.Tests;

public abstract class ApiTest
{
    private string _database = "";

    private protected HarbourApi Api { get; private set; } = null!;

    [SetUp]
    public async Task StartApiAsync()
    {
        _database = await TestDatabases.CreateAsync();
        Api = new HarbourApi(_database);
    }

    [TearDown]
    public async Task StopApiAsync()
    {
        await Api.DisposeAsync();
        await TestDatabases.DropAsync(_database);
    }
}
