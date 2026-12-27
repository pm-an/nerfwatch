using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;
using NUnit.Framework;

namespace SlackWater.Api.Tests;

/// <summary>Runs the API on a database of its own, which starts empty and is dropped afterwards.</summary>
public abstract class ApiTest
{
    private const string ServerVariable = "ConnectionStrings__SlackWater";

    private string _database = "";
    private string _connectionString = "";
    private WebApplicationFactory<Program>? _factory;

    protected HttpClient Client { get; private set; } = null!;

    private static string Server => Environment.GetEnvironmentVariable(ServerVariable)
        ?? throw new InvalidOperationException($"Set {ServerVariable} to a PostgreSQL server.");

    [SetUp]
    public async Task StartApi()
    {
        _database = "slackwater_test_" + Guid.NewGuid().ToString("N");
        await OnServerAsync($"CREATE DATABASE {_database}");
        _connectionString = new NpgsqlConnectionStringBuilder(Server) { Database = _database }.ConnectionString;
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(
            builder => builder.UseSetting("ConnectionStrings:SlackWater", _connectionString));
        Client = _factory.CreateClient();
    }

    [TearDown]
    public async Task StopApi()
    {
        Client.Dispose();
        await _factory!.DisposeAsync();
        NpgsqlConnection.ClearAllPools();
        await OnServerAsync($"DROP DATABASE {_database} WITH (FORCE)");
    }

    private static async Task OnServerAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(Server);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    protected static string[] Words(params string[] words) => words;

    protected async Task<long> CountAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        return (long)(await command.ExecuteScalarAsync())!;
    }

    protected static DateTimeOffset At(string time) =>
        DateTimeOffset.Parse(time + "Z", CultureInfo.InvariantCulture);

    protected static object NewCall(
        string vessel = "Tern",
        string requested = "2027-03-01T10:00:00Z",
        int stayMinutes = 180,
        double length = 80,
        double draught = 6.4,
        int priority = 1) =>
        new
        {
            vesselName = vessel,
            length,
            draught,
            needsShorePower = false,
            requestedArrival = requested,
            stayMinutes,
            priority,
        };

    protected async Task<JsonElement> CreateAsync(object call) =>
        await ReadAsync(await Client.PostAsJsonAsync("/api/calls", call), HttpStatusCode.Created);

    protected Task<HttpResponseMessage> PlanAsync(JsonElement call, string berth, string arrival, int revision = 1) =>
        Client.PutAsJsonAsync($"/api/calls/{Id(call)}/plan", new { berth, arrival, expectedRevision = revision });

    protected async Task<JsonElement> GetAsync(string path) =>
        await ReadAsync(await Client.GetAsync(new Uri(path, UriKind.Relative)), HttpStatusCode.OK);

    protected static async Task<JsonElement> ReadAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.That(response.StatusCode, Is.EqualTo(expected), body);
        return JsonSerializer.Deserialize<JsonElement>(body);
    }

    protected static async Task<JsonElement> ProblemAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        var problem = await ReadAsync(response, expected);
        Assert.That(response.Content.Headers.ContentType?.MediaType, Is.EqualTo("application/problem+json"));
        return problem;
    }

    protected static string Id(JsonElement call) => Text(call, "id");

    protected static string Text(JsonElement element, string property) => element.GetProperty(property).GetString()!;

    protected static IEnumerable<string> Texts(JsonElement array, string property) =>
        array.EnumerateArray().Select(element => Text(element, property));
}
