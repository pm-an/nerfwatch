using System.Globalization;

namespace SlackWater.Api.Tests;

/// <summary>A test with a harbour of its own.</summary>
public abstract class ApiTest
{
    private HarbourApi? _api;

    private protected HarbourApi Api => _api ?? throw new InvalidOperationException("The harbour has not started.");

    [SetUp]
    public async Task StartAsync() => _api = await HarbourApi.StartAsync();

    [TearDown]
    public async Task StopAsync()
    {
        if (_api is not null)
        {
            await _api.DisposeAsync();
        }
    }

    protected static DateTimeOffset Utc(string time) => DateTimeOffset.Parse(time, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);
}
