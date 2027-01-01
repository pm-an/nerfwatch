using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace SlackWater.Api.Tests;

/// <summary>Gives every test the real API on a new PostgreSQL database with the seed.</summary>
public abstract class ApiTest
{
    private const string ConnectionVariable = "ConnectionStrings__SlackWater";

    private WebApplicationFactory<Program> _api = null!;
    private string _connectionString = null!;

    protected HttpClient Client { get; private set; } = null!;

    [SetUp]
    public void StartApi()
    {
        var server = Environment.GetEnvironmentVariable(ConnectionVariable)
            ?? throw new InvalidOperationException($"{ConnectionVariable} must point to a PostgreSQL server.");
        _connectionString = new NpgsqlConnectionStringBuilder(server) { Database = $"test_{Guid.NewGuid():N}", Pooling = false }.ConnectionString;
        _api = new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
            host.UseSetting("ConnectionStrings:SlackWater", _connectionString));
        Client = _api.CreateClient();
    }

    [TearDown]
    public async Task StopApiAsync()
    {
        Client.Dispose();
        await _api.DisposeAsync();
        var database = new NpgsqlConnectionStringBuilder(_connectionString).Database;
        await ExecuteAsync(new NpgsqlConnectionStringBuilder(_connectionString) { Database = "postgres" }.ConnectionString, $"DROP DATABASE \"{database}\" WITH (FORCE)");
    }

    protected static object NewCall(
        string vesselName = "Aurora",
        decimal length = 80,
        decimal draught = 2,
        bool needsShorePower = false,
        string requestedArrival = "2027-03-01T08:00:00Z",
        int stayMinutes = 180,
        int priority = 1) =>
        new { vesselName, length, draught, needsShorePower, requestedArrival, stayMinutes, priority };

    protected async Task<JsonElement> SendAsync(HttpMethod method, string address, object? body = null, HttpStatusCode expected = HttpStatusCode.OK)
    {
        using var request = new HttpRequestMessage(method, address) { Content = body is null ? null : JsonContent.Create(body) };
        using var response = await Client.SendAsync(request);
        return await ReadAsync(response, expected);
    }

    /// <summary>Checks the status and, for an error, that the answer is a problem document.</summary>
    protected static async Task<JsonElement> ReadAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.That(response.StatusCode, Is.EqualTo(expected), text);
        var json = JsonSerializer.Deserialize<JsonElement>(text);
        if ((int)expected > 399)
        {
            Assert.Multiple(() =>
            {
                Assert.That(response.Content.Headers.ContentType?.MediaType, Is.EqualTo("application/problem+json"));
                Assert.That(json.GetProperty("status").GetInt32(), Is.EqualTo((int)expected));
            });
        }

        return json;
    }

    protected Task<JsonElement> GetAsync(string address) => SendAsync(HttpMethod.Get, address);

    protected async Task<Guid> CreateAsync(object call) =>
        (await SendAsync(HttpMethod.Post, "/api/calls", call, HttpStatusCode.Created)).GetProperty("id").GetGuid();

    protected Task<JsonElement> PlanAsync(Guid id, string berth, string arrival, int revision = 1, HttpStatusCode expected = HttpStatusCode.OK) =>
        SendAsync(HttpMethod.Put, $"/api/calls/{id}/plan", new { berth, arrival, expectedRevision = revision }, expected);

    protected Task<JsonElement> AddClosureAsync(string from, string to, HttpStatusCode expected = HttpStatusCode.Created) =>
        SendAsync(HttpMethod.Post, "/api/closures", new { from, to, reason = "Dredging" }, expected);

    protected async Task<JsonElement> FindOnBoardAsync(Guid id)
    {
        var board = await GetAsync("/api/board?from=2027-03-01T00:00:00Z&to=2027-03-04T00:00:00Z");
        return board.GetProperty("calls").EnumerateArray().Single(call => call.GetProperty("id").GetGuid() == id);
    }

    protected async Task<long> CountAsync(string table)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"SELECT count(*) FROM {table}", connection);
        return (long)(await command.ExecuteScalarAsync())!;
    }

    protected static void AssertViolations(JsonElement problem, params string[] expected) =>
        Assert.That(problem.GetProperty("violations").EnumerateArray().Select(code => code.GetString()), Is.EquivalentTo(expected));

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}
