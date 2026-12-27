using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace SlackWater.Api.Tests;

/// <summary>Gives every test an instance and a harbour of its own, with only the seed.</summary>
[Parallelizable(ParallelScope.All)]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal abstract class ApiTest
{
    protected const string Morning = "2027-03-01T08:00:00Z";
    protected const string Evening = "2027-03-01T16:45:00Z";

    protected SlackWaterApi Api { get; private set; } = null!;

    protected HttpClient Client { get; private set; } = null!;

    [SetUp]
    public void Start()
    {
        Api = new SlackWaterApi();
        Client = Api.CreateClient();
    }

    [TearDown]
    public async Task StopAsync()
    {
        Client.Dispose();
        await Api.DisposeAsync();
    }

    protected static JsonObject NewCall(string name = "Maren", string requested = Morning, int stay = 180, double draught = 4.5) => new()
    {
        ["vesselName"] = name,
        ["length"] = 80,
        ["draught"] = draught,
        ["needsShorePower"] = false,
        ["requestedArrival"] = requested,
        ["stayMinutes"] = stay,
    };

    protected static JsonObject Plan(string berth, string arrival, int revision) => new()
    {
        ["berth"] = berth,
        ["arrival"] = arrival,
        ["expectedRevision"] = revision,
    };

    protected static JsonObject Stay(JsonNode call, string berth, string arrival)
    {
        var stay = Plan(berth, arrival, (int)call["revision"]!);
        stay["callId"] = (string)call["id"]!;
        return stay;
    }

    protected static JsonObject DayPlan(params JsonObject[] stays) => new() { ["stays"] = new JsonArray([.. stays]) };

    protected static async Task<JsonNode> ReadAsync(HttpResponseMessage response, HttpStatusCode expected = HttpStatusCode.OK)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.That(response.StatusCode, Is.EqualTo(expected), text);
        if (response.StatusCode >= HttpStatusCode.BadRequest)
        {
            Assert.That(response.Content.Headers.ContentType?.MediaType, Is.EqualTo("application/problem+json"));
        }

        return JsonNode.Parse(text)!;
    }

    protected static string[] Violations(JsonNode problem) => [.. problem["violations"]!.AsArray().Select(code => (string)code!)];

    protected async Task<JsonNode> CreateAsync(JsonObject call) =>
        await ReadAsync(await Client.PostAsJsonAsync("/api/calls", call), HttpStatusCode.Created);

    protected Task<HttpResponseMessage> PutPlanAsync(JsonNode call, string berth, string arrival) =>
        Client.PutAsJsonAsync($"/api/calls/{call["id"]}/plan", Plan(berth, arrival, (int)call["revision"]!));

    protected async Task<JsonNode> PlannedAsync(string berth, string arrival, JsonObject call) =>
        await ReadAsync(await PutPlanAsync(await CreateAsync(call), berth, arrival));

    protected async Task<JsonNode> BoardAsync(string from = "2027-03-01T00:00:00Z", string to = "2027-03-03T00:00:00Z") =>
        await ReadAsync(await Client.GetAsync($"/api/board?from={Uri.EscapeDataString(from)}&to={Uri.EscapeDataString(to)}"));

    protected async Task<JsonNode> OnBoardAsync(JsonNode call) =>
        (await BoardAsync())["calls"]!.AsArray().Single(shown => (string)shown!["id"]! == (string)call["id"]!)!;

    protected async Task<string[]> HistoryAsync(JsonNode call) =>
    [
        .. (await ReadAsync(await Client.GetAsync($"/api/calls/{call["id"]}/history"))).AsArray()
            .Select(line => (string)line!["kind"]!),
    ];
}
