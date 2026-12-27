namespace SlackWater.Api.Tests;

/// <summary>Gives every test an API with only the seed in it.</summary>
[Parallelizable(ParallelScope.Self)]
public abstract class ApiTest
{
    private HarbourApi? api;

    private protected HarbourApi Api => api ?? throw new InvalidOperationException("The API has not started.");

    [SetUp]
    public async Task StartAsync() => api = await HarbourApi.StartAsync();

    [TearDown]
    public async Task StopAsync()
    {
        if (api is not null)
        {
            await api.DisposeAsync();
        }
    }

    private protected static async Task AssertProblemAsync(HttpResponseMessage answer, HttpStatusCode status)
    {
        var body = await answer.Content.ReadAsStringAsync();
        Assert.That(answer.StatusCode, Is.EqualTo(status), body);
        Assert.That(answer.Content.Headers.ContentType?.MediaType, Is.EqualTo("application/problem+json"));
        Assert.That(JsonNode.Parse(body)!["status"]!.GetValue<int>(), Is.EqualTo((int)status));
    }
}
