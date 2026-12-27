using NUnit.Framework;

namespace SlackWater.Api.Tests;

/// <summary>Gives every test class its own API and database, and every test an empty harbour.</summary>
public abstract class ApiFixture
{
    internal HarbourApi Api { get; private set; } = null!;

    [OneTimeSetUp]
    public async Task StartAsync() => Api = await HarbourApi.StartAsync();

    [SetUp]
    public Task ClearAsync() => Api.ClearAsync();

    [OneTimeTearDown]
    public async Task StopAsync() => await Api.DisposeAsync();
}
