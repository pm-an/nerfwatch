using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace SlackWater.Api.Tests;

/// <summary>Talks to the API in plain JSON, so that the tests see what a client sees.</summary>
public abstract class HarbourFixture : IAsyncDisposable
{
    private TestHarbour _harbour = null!;

    private protected TestHarbour Harbour => _harbour;

    protected HttpClient Client { get; private set; } = null!;

    [OneTimeSetUp]
    public void StartHarbour()
    {
        _harbour = new TestHarbour();
        Client = _harbour.CreateClient();
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await _harbour.DisposeAsync();
        GC.SuppressFinalize(this);
    }

    [SetUp]
    public Task ClearHarbour() => _harbour.ClearCallsAndClosuresAsync();

    protected static JsonObject NewCall(
        string vesselName = "Aurora",
        string requestedArrival = "2027-03-01T10:00:00Z",
        int stayMinutes = 180,
        double length = 80,
        double draught = 2) => new()
        {
            ["vesselName"] = vesselName,
            ["length"] = length,
            ["draught"] = draught,
            ["needsShorePower"] = false,
            ["requestedArrival"] = requestedArrival,
            ["stayMinutes"] = stayMinutes,
        };

    protected static JsonObject NewPlan(string berth, string arrival, int expectedRevision = 1) =>
        new() { ["berth"] = berth, ["arrival"] = arrival, ["expectedRevision"] = expectedRevision };

    protected static JsonObject NewStay(string callId, string berth, string arrival, int expectedRevision = 1)
    {
        var stay = NewPlan(berth, arrival, expectedRevision);
        stay["callId"] = callId;
        return stay;
    }

    protected static JsonObject NewDayPlan(params JsonObject[] stays) => new() { ["stays"] = new JsonArray([.. stays]) };

    protected async Task<(HttpStatusCode Status, JsonNode Body)> SendAsync(HttpMethod method, string path, JsonNode? body = null)
    {
        using var request = new HttpRequestMessage(method, path) { Content = body is null ? null : JsonContent.Create(body) };
        using var response = await Client.SendAsync(request);
        return (response.StatusCode, JsonNode.Parse(await response.Content.ReadAsStringAsync())!);
    }

    protected async Task<JsonNode> SendForAsync(HttpStatusCode expected, HttpMethod method, string path, JsonNode? body = null)
    {
        var (status, answer) = await SendAsync(method, path, body);
        Assert.That(status, Is.EqualTo(expected), answer.ToJsonString());
        return answer;
    }

    protected Task<JsonNode> GetAsync(string path) => SendForAsync(HttpStatusCode.OK, HttpMethod.Get, path);

    protected async Task<string> CreateCallAsync(JsonObject? call = null) =>
        Text(await SendForAsync(HttpStatusCode.Created, HttpMethod.Post, "/api/calls", call ?? NewCall()), "id");

    protected Task<JsonNode> PlanAsync(string id, string berth, string arrival, int expectedRevision = 1) =>
        SendForAsync(HttpStatusCode.OK, HttpMethod.Put, $"/api/calls/{id}/plan", NewPlan(berth, arrival, expectedRevision));

    protected Task<JsonNode> CloseAsync(string from, string to, string reason = "Dredging") =>
        SendForAsync(
            HttpStatusCode.Created, HttpMethod.Post, "/api/closures", new JsonObject { ["from"] = from, ["to"] = to, ["reason"] = reason });

    protected async Task<string[]> HistoryAsync(string id) => Texts(await GetAsync($"/api/calls/{id}/history"), "kind");

    protected static string Text(JsonNode node, string property) => node[property]!.GetValue<string>();

    protected static string[] Texts(JsonNode list, string property) => [.. list.AsArray().Select(item => Text(item!, property))];

    protected static string[] Texts(JsonNode list) => [.. list.AsArray().Select(item => item!.GetValue<string>())];
}
