using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace SlackWater.Api.Tests;

/// <summary>Every test gets a new harbour with the seed. Requests and answers are plain JSON, as a client sees them.</summary>
[Parallelizable(ParallelScope.All)]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public abstract class ApiTest
{
    protected const string BoardPeriod = "/api/board?from=2027-03-01T00:00:00Z&to=2027-03-03T00:00:00Z";

    internal ApiHost Host { get; private set; } = null!;

    protected HttpClient Client { get; private set; } = null!;

    [SetUp]
    public async Task StartHost()
    {
        Host = await ApiHost.StartAsync();
        Client = Host.CreateClient();
    }

    [TearDown]
    public async Task StopHost()
    {
        Client.Dispose();
        await Host.DisposeAsync();
    }

    protected static object Ship(
        string name = "Vega",
        decimal length = 80,
        decimal draught = 6.4m,
        string requestedArrival = "2027-03-01T10:00:00Z",
        int stayMinutes = 180,
        int priority = 1) =>
        new { vesselName = name, length, draught, needsShorePower = false, requestedArrival, stayMinutes, priority };

    protected static async Task<JsonNode> ReadAsync(HttpResponseMessage response, HttpStatusCode expected = HttpStatusCode.OK)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.That(response.StatusCode, Is.EqualTo(expected), body);
        return JsonNode.Parse(body)!;
    }

    protected static async Task<JsonNode> AssertProblemAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        var problem = await ReadAsync(response, expected);
        Assert.Multiple(() =>
        {
            Assert.That(response.Content.Headers.ContentType?.MediaType, Is.EqualTo("application/problem+json"));
            Assert.That((int?)problem["status"], Is.EqualTo((int)expected));
        });
        return problem;
    }

    protected static string[] List(params string[] texts) => texts;

    protected static string[] TextsOf(JsonNode? list) => [.. list!.AsArray().Select(item => (string)item!)];

    protected async Task<JsonNode> GetAsync(string address) => await ReadAsync(await Client.GetAsync(address));

    protected async Task<JsonNode> CreateAsync(object ship) =>
        await ReadAsync(await Client.PostAsJsonAsync("/api/calls", ship), HttpStatusCode.Created);

    protected Task<HttpResponseMessage> PlanAsync(JsonNode call, string berth, string arrival, int? revision = null) =>
        Client.PutAsJsonAsync($"/api/calls/{call["id"]}/plan", new { berth, arrival, expectedRevision = revision ?? (int)call["revision"]! });

    protected async Task<JsonNode> PlannedAsync(object ship, string berth, string arrival) =>
        await ReadAsync(await PlanAsync(await CreateAsync(ship), berth, arrival));

    protected Task<HttpResponseMessage> CancelAsync(JsonNode call, int? revision = null) =>
        Client.PostAsJsonAsync($"/api/calls/{call["id"]}/cancel", new { expectedRevision = revision ?? (int)call["revision"]! });

    protected Task<HttpResponseMessage> CloseAsync(string from, string to, string reason = "Dredging") =>
        Client.PostAsJsonAsync("/api/closures", new { from, to, reason });

    protected Task<HttpResponseMessage> SendAsync(HttpMethod method, string address, string body, string mediaType = "application/json") =>
        Client.SendAsync(new HttpRequestMessage(method, address) { Content = new StringContent(body, Encoding.UTF8, mediaType) });

    protected async Task AssertRecordedChangesAsync(int expected)
    {
        var events = await Host.QueryAsync<long>("SELECT count(*) FROM call_events");
        var messages = await Host.QueryAsync<long>("SELECT count(*) FROM outbox_messages");
        Assert.That((events, messages), Is.EqualTo(((long)expected, (long)expected)));
    }

    protected static string Json(object value) => JsonSerializer.Serialize(value);
}
