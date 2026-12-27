using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using SlackWater.Application.Board;
using SlackWater.Application.Calls;
using SlackWater.Application.DayPlans;

namespace SlackWater.Api.Tests;

/// <summary>A running API on an empty database, and short ways to talk to it.</summary>
internal sealed class HarbourApi : IAsyncDisposable
{
    private const string ProblemJson = "application/problem+json";

    private static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private readonly WebApplicationFactory<Program> _server;

    private HarbourApi(TestDatabase database)
    {
        Database = database;
        _server = new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
        {
            host.UseEnvironment("Development");
            host.UseSetting("ConnectionStrings:SlackWater", database.ConnectionString);
            host.UseSetting("Logging:LogLevel:Default", "None");
        });
        Client = _server.CreateClient();
    }

    public TestDatabase Database { get; }

    public HttpClient Client { get; }

    public static async Task<HarbourApi> StartAsync()
    {
        var database = new TestDatabase();
        await database.CreateAsync();
        return new HarbourApi(database);
    }

    public async Task<CallResponse> CreateCallAsync(
        string arrival, double stayHours = 3, decimal draught = 3, decimal length = 80, int priority = 1, string name = "Tern")
    {
        var response = await Client.PostAsJsonAsync("/api/calls", new
        {
            vesselName = name, length, draught, needsShorePower = false, requestedArrival = arrival, stayMinutes = (int)(stayHours * 60), priority,
        });
        return await ReadAsync<CallResponse>(response, HttpStatusCode.Created);
    }

    public Task<HttpResponseMessage> TryPlanAsync(Guid call, string berth, string arrival, int expectedRevision) =>
        Client.PutAsJsonAsync($"/api/calls/{call}/plan", new { berth, arrival, expectedRevision });

    public async Task<CallResponse> PlanAsync(CallResponse call, string berth, string arrival) =>
        await ReadAsync<CallResponse>(await TryPlanAsync(call.Id, berth, arrival, call.Revision));

    public Task<HttpResponseMessage> TryCancelAsync(Guid call, int expectedRevision) =>
        Client.PostAsJsonAsync($"/api/calls/{call}/cancel", new { expectedRevision });

    public Task<HttpResponseMessage> TryCloseAsync(string from, string to, string reason = "Dredging") =>
        Client.PostAsJsonAsync("/api/closures", new { from, to, reason });

    public Task<HttpResponseMessage> TrySaveDayPlanAsync(params DayPlanStay[] stays) =>
        Client.PutAsJsonAsync("/api/day-plan", new { stays });

    public async Task<BoardResponse> BoardAsync(string from = "2027-03-01T00:00Z", string to = "2027-03-03T00:00Z") =>
        await ReadAsync<BoardResponse>(await Client.GetAsync(BoardAddress(from, to)));

    public async Task<EventResponse[]> HistoryAsync(Guid call) =>
        await ReadAsync<EventResponse[]>(await Client.GetAsync(new Uri($"/api/calls/{call}/history", UriKind.Relative)));

    public async Task<SlotResponse?> SuggestionAsync(Guid call) =>
        (await ReadAsync<SuggestionResponse>(await Client.GetAsync(new Uri($"/api/calls/{call}/suggestion", UriKind.Relative)))).Slot;

    public async Task<DayPlanResponse> DayPlanAsync() =>
        await ReadAsync<DayPlanResponse>(await Client.GetAsync(new Uri("/api/day-plan", UriKind.Relative)));

    public static Uri BoardAddress(string from, string to) =>
        new($"/api/board?from={Uri.EscapeDataString(from)}&to={Uri.EscapeDataString(to)}", UriKind.Relative);

    public static async Task<T> ReadAsync<T>(HttpResponseMessage response, HttpStatusCode expected = HttpStatusCode.OK)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.That(response.StatusCode, Is.EqualTo(expected), body);
        return JsonSerializer.Deserialize<T>(body, _json) ?? throw new AssertionException("The answer is empty.");
    }

    /// <summary>Checks that an answer is a problem document with a status, and returns the document.</summary>
    public static async Task<JsonElement> ReadProblemAsync(HttpResponseMessage response, int expected)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.That((int)response.StatusCode, Is.EqualTo(expected), body);
        Assert.That(response.Content.Headers.ContentType?.MediaType, Is.EqualTo(ProblemJson));
        var problem = JsonDocument.Parse(body).RootElement;
        Assert.That(problem.GetProperty("status").GetInt32(), Is.EqualTo(expected));
        return problem;
    }

    public static async Task<string[]> ReadViolationsAsync(HttpResponseMessage response) =>
        [.. (await ReadProblemAsync(response, 422)).GetProperty("violations").EnumerateArray().Select(code => code.GetString() ?? "")];

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await _server.DisposeAsync();
        await Database.DisposeAsync();
    }
}
