using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;
using NUnit.Framework;

[assembly: Parallelizable(ParallelScope.Fixtures)]
[assembly: LevelOfParallelism(4)]

namespace SlackWater.Api.Tests;

/// <summary>Each test gets the API on an empty database of its own.</summary>
public abstract class ApiTest
{
    private string _database = string.Empty;
    private WebApplicationFactory<Program> _factory = null!;

    protected HttpClient Client { get; private set; } = null!;

    private static string Server => Environment.GetEnvironmentVariable("ConnectionStrings__SlackWater")
        ?? throw new InvalidOperationException("The tests need ConnectionStrings__SlackWater.");

    private string ConnectionString => new NpgsqlConnectionStringBuilder(Server) { Database = _database, Pooling = false }.ConnectionString;

    [SetUp]
    public async Task StartAsync()
    {
        _database = $"slackwater_test_{Guid.NewGuid():N}";
        await OnServerAsync($"CREATE DATABASE {_database}");
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(
            builder => builder.UseSetting("ConnectionStrings:SlackWater", ConnectionString));
        Client = _factory.CreateClient();
    }

    [TearDown]
    public async Task StopAsync()
    {
        Client.Dispose();
        await _factory.DisposeAsync();
        await OnServerAsync($"DROP DATABASE {_database} WITH (FORCE)");
    }

    protected async Task<long> CountAsync(string table)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"SELECT count(*) FROM {table}", connection);
        return (long)(await command.ExecuteScalarAsync())!;
    }

    protected static async Task<JsonElement> ReadAsync(HttpResponseMessage response, HttpStatusCode expected = HttpStatusCode.OK)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.That(response.StatusCode, Is.EqualTo(expected), body);
        if ((int)expected >= 400)
        {
            Assert.That(response.Content.Headers.ContentType?.MediaType, Is.EqualTo("application/problem+json"));
        }

        return JsonDocument.Parse(body).RootElement;
    }

    protected async Task<JsonElement> GetAsync(string url, HttpStatusCode expected = HttpStatusCode.OK) =>
        await ReadAsync(await Client.GetAsync(new Uri(url, UriKind.Relative)), expected);

    protected async Task<JsonElement> PostAsync(string url, object body, HttpStatusCode expected = HttpStatusCode.OK) =>
        await ReadAsync(await Client.PostAsJsonAsync(url, body), expected);

    protected async Task<JsonElement> PutAsync(string url, object body, HttpStatusCode expected = HttpStatusCode.OK) =>
        await ReadAsync(await Client.PutAsJsonAsync(url, body), expected);

    protected Task<JsonElement> CreateCallAsync(
        string requested = "2027-03-01T08:00:00Z",
        int stayMinutes = 540,
        double length = 80,
        double draught = 6.4,
        int priority = 1,
        string vessel = "Morning Tern") =>
        PostAsync(
            "/api/calls",
            new { vesselName = vessel, length, draught, needsShorePower = false, requestedArrival = requested, stayMinutes, priority },
            HttpStatusCode.Created);

    protected static string Id(JsonElement call) => call.GetProperty("id").GetString()!;

    protected Task<JsonElement> PlanAsync(
        JsonElement call, string berth, string arrival, int revision = 1, HttpStatusCode expected = HttpStatusCode.OK) =>
        PutAsync($"/api/calls/{Id(call)}/plan", new { berth, arrival, expectedRevision = revision }, expected);

    protected static string[] Texts(JsonElement array, string property) =>
        [.. array.EnumerateArray().Select(item => item.GetProperty(property).ToString())];

    protected static string[] Words(params string[] words) => words;

    private static async Task OnServerAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(new NpgsqlConnectionStringBuilder(Server) { Pooling = false }.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}
