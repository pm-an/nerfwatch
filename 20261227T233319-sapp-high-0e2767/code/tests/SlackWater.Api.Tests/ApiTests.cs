using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace SlackWater.Api.Tests;

/// <summary>Runs every test of a fixture against the seed harbour, over HTTP only.</summary>
public abstract class ApiTests
{
    private HarbourApi _api = null!;

    protected HttpClient Client { get; private set; } = null!;

    [OneTimeSetUp]
    public async Task StartApi()
    {
        _api = await HarbourApi.StartAsync();
        Client = _api.CreateClient();
    }

    [SetUp]
    public Task ClearHarbour() => _api.ClearAsync();

    [OneTimeTearDown]
    public async Task StopApi()
    {
        Client.Dispose();
        await _api.DropDatabaseAsync();
    }

    protected Task<long> CountAsync(string table) => _api.CountAsync(table);

    protected static object NewCall(
        string requested,
        int stayMinutes = 180,
        double draught = 6.4,
        string name = "Aurora",
        int priority = 1) => new
        {
            vesselName = name,
            length = 80,
            draught,
            needsShorePower = false,
            requestedArrival = requested,
            stayMinutes,
            priority,
        };

    protected async Task<JsonElement> CreateAsync(object call) =>
        await ReadAsync(await Client.PostAsJsonAsync("/api/calls", call), HttpStatusCode.Created);

    /// <summary>A small ship with one hour at the berth, which fits at any height of the tide.</summary>
    protected Task<JsonElement> CreateSmallAsync(string requested, string name = "Tern", int stayMinutes = 60) =>
        CreateAsync(NewCall(requested, stayMinutes, draught: 2, name));

    protected Task<HttpResponseMessage> PutPlanAsync(JsonElement call, string berth, string arrival) =>
        Client.PutAsJsonAsync(
            $"/api/calls/{IdOf(call)}/plan",
            new { berth, arrival, expectedRevision = call.GetProperty("revision").GetInt32() });

    protected async Task<JsonElement> PlanAsync(JsonElement call, string berth, string arrival) =>
        await ReadAsync(await PutPlanAsync(call, berth, arrival), HttpStatusCode.OK);

    protected async Task<JsonElement> GetAsync(string address) =>
        await ReadAsync(await Client.GetAsync(address), HttpStatusCode.OK);

    /// <summary>The kinds of all events of a call, newest first.</summary>
    protected async Task<string> GetKindsAsync(JsonElement call) =>
        Texts(await GetAsync($"/api/calls/{IdOf(call)}/history"), "kind");

    protected static async Task<JsonElement> ReadAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.That(response.StatusCode, Is.EqualTo(expected), body);
        return JsonElement.Parse(body);
    }

    protected static async Task<JsonElement> ReadProblemAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        var problem = await ReadAsync(response, expected);
        Assert.That(response.Content.Headers.ContentType?.MediaType, Is.EqualTo("application/problem+json"));
        Assert.That(problem.GetProperty("status").GetInt32(), Is.EqualTo((int)expected));
        return problem;
    }

    /// <summary>The codes of all broken rules in alphabetical order.</summary>
    protected static async Task<string> ReadViolationsAsync(HttpResponseMessage response)
    {
        var problem = await ReadProblemAsync(response, HttpStatusCode.UnprocessableEntity);
        return string.Join(", ", problem.GetProperty("violations").EnumerateArray().Select(code => code.GetString()).Order());
    }

    protected static string Texts(JsonElement list, string property) =>
        string.Join(", ", list.EnumerateArray().Select(item => Text(item, property)));

    protected static string IdOf(JsonElement call) => Text(call, "id");

    protected static string Text(JsonElement element, string property) => element.GetProperty(property).ToString();
}
