using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace SlackWater.Api.Tests;

/// <summary>The running API on a database of its own, seen only through HTTP and its tables.</summary>
internal sealed class HarbourApi(string database) : WebApplicationFactory<Program>
{
    public const string MorningArrival = "2027-03-01T08:00:00Z";

    public HttpClient Client => field ??= CreateClient();

    public async Task StartAsync()
    {
        using var health = await Client.GetAsync("/health");
        health.EnsureSuccessStatusCode();
    }

    /// <summary>A ship that fits everywhere at any tide, unless the changes say otherwise.</summary>
    public static Dictionary<string, object?> Ship(string name, string requested = MorningArrival, int stayMinutes = 180, params (string Name, object? Value)[] changes)
    {
        var ship = new Dictionary<string, object?>
        {
            ["vesselName"] = name,
            ["length"] = 80,
            ["draught"] = 3.0,
            ["needsShorePower"] = false,
            ["requestedArrival"] = requested,
            ["stayMinutes"] = stayMinutes,
        };
        foreach (var (field, value) in changes)
        {
            ship[field] = value;
        }

        return ship;
    }

    public async Task<JsonElement> CreateCallAsync(Dictionary<string, object?> ship) =>
        await ReadAsync(await Client.PostAsJsonAsync("/api/calls", ship), HttpStatusCode.Created);

    public Task<HttpResponseMessage> PlanAsync(string callId, string berth, string arrival, int expectedRevision) =>
        Client.PutAsJsonAsync($"/api/calls/{callId}/plan", new { berth, arrival, expectedRevision });

    public async Task<JsonElement> PlannedCallAsync(string name, string berth, string arrival, int stayMinutes = 180)
    {
        var call = await CreateCallAsync(Ship(name, arrival, stayMinutes));
        return await ReadAsync(await PlanAsync(call.Id(), berth, arrival, 1));
    }

    public Task<HttpResponseMessage> CancelAsync(string callId, int expectedRevision) =>
        Client.PostAsJsonAsync($"/api/calls/{callId}/cancel", new { expectedRevision });

    public Task<HttpResponseMessage> CloseAsync(string from, string to, string reason = "Dredging") =>
        Client.PostAsJsonAsync("/api/closures", new { from, to, reason });

    public Task<HttpResponseMessage> SaveDayPlanAsync(params object?[] stays) => Client.PutAsJsonAsync("/api/day-plan", new { stays });

    public async Task<JsonElement> GetAsync(string address) => await ReadAsync(await Client.GetAsync(address));

    public Task<JsonElement> BoardAsync(string from = "2027-03-01T00:00Z", string to = "2027-03-03T00:00Z") =>
        GetAsync($"/api/board?from={Uri.EscapeDataString(from)}&to={Uri.EscapeDataString(to)}");

    public Task<HttpResponseMessage> SendAsync(HttpMethod method, string address, string? json = null) =>
        Client.SendAsync(new HttpRequestMessage(method, address)
        {
            Content = json is null ? null : new StringContent(json, Encoding.UTF8, "application/json"),
        });

    public static async Task<JsonElement> ReadAsync(HttpResponseMessage response, HttpStatusCode expected = HttpStatusCode.OK)
    {
        using (response)
        {
            var body = await response.Content.ReadAsStringAsync();
            Assert.That(response.StatusCode, Is.EqualTo(expected), body);
            return JsonDocument.Parse(body).RootElement;
        }
    }

    public static async Task<JsonElement> ReadProblemAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        Assert.That(response.Content.Headers.ContentType?.MediaType, Is.EqualTo("application/problem+json"), response.StatusCode.ToString());
        var problem = await ReadAsync(response, expected);
        Assert.That(problem.GetProperty("status").GetInt32(), Is.EqualTo((int)expected));
        return problem;
    }

    public async Task<long> CountAsync(string table)
    {
        await using var connection = new NpgsqlConnection(TestDatabases.ConnectionTo(database));
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"SELECT count(*) FROM {table}", connection);
        return (long)(await command.ExecuteScalarAsync())!;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseSetting("ConnectionStrings:SlackWater", TestDatabases.ConnectionTo(database));
}
