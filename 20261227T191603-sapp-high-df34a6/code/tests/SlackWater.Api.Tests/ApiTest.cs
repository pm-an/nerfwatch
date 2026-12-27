using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace SlackWater.Api.Tests;

/// <summary>Starts one server per class and gives every test a harbour with only the seed in it.</summary>
public abstract class ApiTest
{
    internal TestServer Server { get; private set; } = null!;

    protected HttpClient Client { get; private set; } = null!;

    [OneTimeSetUp]
    public async Task StartServer()
    {
        Server = await TestServer.StartAsync();
        Client = Server.CreateClient();
    }

    [OneTimeTearDown]
    public async Task StopServer()
    {
        Client.Dispose();
        await Server.DisposeAsync();
        await Server.DeleteDatabaseAsync();
    }

    [SetUp]
    public Task EmptyHarbour() => Server.RunSqlAsync("TRUNCATE calls, closures, call_events, outbox_messages");

    /// <summary>The ship of the worked examples, with the given fields changed.</summary>
    protected static JsonObject Ship(params (string Field, JsonNode? Value)[] changes)
    {
        var ship = new JsonObject
        {
            ["vesselName"] = "Aurora",
            ["length"] = 80,
            ["draught"] = 6.4,
            ["needsShorePower"] = false,
            ["requestedArrival"] = "2027-03-01T10:00:00Z",
            ["stayMinutes"] = 180,
        };
        foreach (var (field, value) in changes)
        {
            ship[field] = value;
        }

        return ship;
    }

    protected static JsonObject StayOf(JsonObject call, string berth, string arrival) => new()
    {
        ["callId"] = call.Text("id"),
        ["berth"] = berth,
        ["arrival"] = arrival,
        ["expectedRevision"] = call.Number("revision"),
    };

    protected Task<HttpResponseMessage> PostAsync(string address, JsonNode body) => Client.PostAsJsonAsync(address, body);

    protected Task<HttpResponseMessage> PutAsync(string address, JsonNode body) => Client.PutAsJsonAsync(address, body);

    protected async Task<JsonObject> CreateCallAsync(params (string Field, JsonNode? Value)[] changes) =>
        await (await PostAsync("/api/calls", Ship(changes))).ReadAsync(HttpStatusCode.Created);

    protected Task<HttpResponseMessage> TryPlanAsync(JsonObject call, string berth, string arrival) =>
        PutAsync(
            $"/api/calls/{call.Text("id")}/plan",
            new JsonObject { ["berth"] = berth, ["arrival"] = arrival, ["expectedRevision"] = call.Number("revision") });

    protected async Task<JsonObject> PlanAsync(JsonObject call, string berth, string arrival) =>
        await (await TryPlanAsync(call, berth, arrival)).ReadAsync(HttpStatusCode.OK);

    protected Task<HttpResponseMessage> TryCancelAsync(JsonObject call) =>
        PostAsync($"/api/calls/{call.Text("id")}/cancel", new JsonObject { ["expectedRevision"] = call.Number("revision") });

    protected Task<HttpResponseMessage> TryCloseAsync(string from, string to, string reason = "Dredging") =>
        PostAsync("/api/closures", new JsonObject { ["from"] = from, ["to"] = to, ["reason"] = reason });

    protected async Task<JsonObject> GetAsync(string address) =>
        await (await Client.GetAsync(address)).ReadAsync(HttpStatusCode.OK);

    protected Task<JsonObject> GetBoardAsync(string from = "2027-03-01T00:00:00Z", string to = "2027-03-03T00:00:00Z") =>
        GetAsync($"/api/board?from={from}&to={to}");

    protected async Task<JsonObject> FindOnBoardAsync(JsonObject call) =>
        (await GetBoardAsync()).Items("calls").Single(other => other.Text("id") == call.Text("id"));

    protected async Task<IReadOnlyList<string>> HistoryOfAsync(JsonObject call)
    {
        var events = await Client.GetFromJsonAsync<JsonArray>($"/api/calls/{call.Text("id")}/history");
        return [.. events!.Select(change => change!.AsObject().Text("kind"))];
    }
}
