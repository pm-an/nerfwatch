using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace SlackWater.Api.Tests;

/// <summary>Starts every test with the seed only, and speaks to the API as a client does: in JSON.</summary>
public abstract class ApiTest
{
    protected const string Morning = "2027-03-01T08:00:00Z";

    private SlackWaterApi? api;
    private HttpClient? client;

    private protected SlackWaterApi Api => api ?? throw new InvalidOperationException("The API has not started.");

    protected HttpClient Client => client ?? throw new InvalidOperationException("The API has not started.");

    [SetUp]
    public async Task StartApi()
    {
        api = await SlackWaterApi.StartAsync();
        client = api.CreateClient();
    }

    [TearDown]
    public async Task StopApi()
    {
        client?.Dispose();
        if (api is not null)
        {
            await api.DisposeAsync();
        }
    }

    /// <summary>A barge that the tide never holds back, so that tests decide what stands in its way.</summary>
    protected static JsonObject Barge(string requested = Morning, int stayMinutes = 120, decimal draught = 2, int priority = 1, string name = "Barge") => new()
    {
        ["vesselName"] = name,
        ["length"] = 80,
        ["draught"] = draught,
        ["needsShorePower"] = false,
        ["requestedArrival"] = requested,
        ["stayMinutes"] = stayMinutes,
        ["priority"] = priority,
    };

    protected static JsonObject Stay(JsonNode call, string berth, string arrival) => new()
    {
        ["callId"] = Text(call, "id"),
        ["berth"] = berth,
        ["arrival"] = arrival,
        ["expectedRevision"] = call["revision"]!.GetValue<int>(),
    };

    protected static JsonObject DayPlan(params JsonObject[] stays) => new() { ["stays"] = new JsonArray([.. stays]) };

    protected static string Text(JsonNode node, string property) => node[property]!.GetValue<string>();

    protected static string[] Texts(JsonNode? array) => [.. array!.AsArray().Select(item => item!.GetValue<string>())];

    protected static void AssertList(IEnumerable<string> actual, params string[] expected) => Assert.That(actual, Is.EqualTo(expected));

    protected static async Task<JsonNode> ReadAsync(HttpResponseMessage response, HttpStatusCode expected = HttpStatusCode.OK)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.That(response.StatusCode, Is.EqualTo(expected), body);
        return JsonNode.Parse(body)!;
    }

    protected static async Task<JsonNode> ReadProblemAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        var problem = await ReadAsync(response, expected);
        Assert.That(response.Content.Headers.ContentType?.MediaType, Is.EqualTo("application/problem+json"));
        Assert.That(problem["status"]!.GetValue<int>(), Is.EqualTo((int)expected));
        return problem;
    }

    protected async Task<JsonNode> GetAsync(string address) => await ReadAsync(await Client.GetAsync(address));

    protected Task<JsonNode> GetBoardAsync(string from = "2027-03-01T00:00:00Z", string to = "2027-03-03T00:00:00Z") =>
        GetAsync($"/api/board?from={from}&to={to}");

    protected async Task<JsonNode> CreateAsync(JsonObject request) =>
        await ReadAsync(await Client.PostAsJsonAsync("/api/calls", request), HttpStatusCode.Created);

    protected Task<HttpResponseMessage> TryPlanAsync(JsonNode call, string berth, string arrival, int? revision = null) =>
        Client.PutAsJsonAsync(
            $"/api/calls/{Text(call, "id")}/plan",
            new { berth, arrival, expectedRevision = revision ?? call["revision"]!.GetValue<int>() });

    protected async Task<JsonNode> PlanAsync(JsonNode call, string berth, string arrival) => await ReadAsync(await TryPlanAsync(call, berth, arrival));

    protected Task<HttpResponseMessage> TryCancelAsync(JsonNode call) =>
        Client.PostAsJsonAsync($"/api/calls/{Text(call, "id")}/cancel", new { expectedRevision = call["revision"]!.GetValue<int>() });

    protected Task<HttpResponseMessage> TryCloseAsync(string from, string to, string reason = "Dredging") =>
        Client.PostAsJsonAsync("/api/closures", new { from, to, reason });
}
