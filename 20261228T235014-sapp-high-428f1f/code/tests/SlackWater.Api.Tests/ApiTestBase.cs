using System.Net;
using System.Text.Json;

namespace SlackWater.Api.Tests;

/// <summary>One API per fixture and an empty harbour per test.</summary>
public abstract class ApiTestBase
{
    private HarbourApi? api;

    internal HarbourApi Api => api ?? throw new InvalidOperationException("The API has not started.");

    [OneTimeSetUp]
    public async Task StartAsync() => api = await HarbourApi.StartAsync();

    [SetUp]
    public Task ClearAsync() => Api.ClearAsync();

    [OneTimeTearDown]
    public async Task StopAsync()
    {
        if (api is not null)
        {
            await api.DisposeAsync();
        }
    }

    /// <summary>Asserts that a request was refused with a problem document, and returns that document.</summary>
    protected static async Task<JsonElement> RefusedAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        ArgumentNullException.ThrowIfNull(response);
        var text = await response.Content.ReadAsStringAsync();
        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(expected), text);
            Assert.That(response.Content.Headers.ContentType?.MediaType, Is.EqualTo("application/problem+json"), text);
        });
        var problem = JsonElement.Parse(text);
        Assert.That(problem.GetProperty("status").GetInt32(), Is.EqualTo((int)expected));
        return problem;
    }
}
