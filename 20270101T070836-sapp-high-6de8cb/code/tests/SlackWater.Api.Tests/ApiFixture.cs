using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;
using NUnit.Framework;

namespace SlackWater.Api.Tests;

/// <summary>The API on a database of its own, emptied of calls and closures before each test.</summary>
public abstract class ApiFixture
{
    private readonly string database = $"slackwater_test_{Guid.NewGuid():N}";
    private WebApplicationFactory<Program> factory = null!;
    private NpgsqlDataSource dataSource = null!;

    protected HttpClient Client { get; private set; } = null!;

    [OneTimeSetUp]
    public void StartApi()
    {
        var connection = new NpgsqlConnectionStringBuilder(Server()) { Database = database }.ConnectionString;
        factory = new WebApplicationFactory<Program>().WithWebHostBuilder(
            builder => builder.UseSetting("ConnectionStrings:SlackWater", connection));
        Client = factory.CreateClient();
        dataSource = NpgsqlDataSource.Create(connection);
    }

    [OneTimeTearDown]
    public async Task StopApi()
    {
        Client.Dispose();
        await factory.DisposeAsync();
        await dataSource.DisposeAsync();
        NpgsqlConnection.ClearAllPools();
        await using var server = NpgsqlDataSource.Create(Server());
        await using var drop = server.CreateCommand($"DROP DATABASE IF EXISTS {database} WITH (FORCE)");
        await drop.ExecuteNonQueryAsync();
    }

    [SetUp]
    public Task EmptyTheHarbour() => ExecuteAsync("TRUNCATE ship_calls, call_events, outbox_messages, closures");

    protected async Task<long> CountAsync(string table)
    {
        await using var command = dataSource.CreateCommand($"SELECT count(*) FROM {table}");
        return (long)(await command.ExecuteScalarAsync())!;
    }

    protected async Task ExecuteAsync(string sql)
    {
        await using var command = dataSource.CreateCommand(sql);
        await command.ExecuteNonQueryAsync();
    }

    protected static object NewCall(
        string vessel = "Tern", string requested = "2027-03-01T10:00:00Z", int stayMinutes = 180,
        decimal length = 80, decimal draught = 6.4m, int? priority = null) => new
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

    protected async Task<JsonElement> GetAsync(string url) =>
        await ReadAsync(await Client.GetAsync(new Uri(url, UriKind.Relative)), HttpStatusCode.OK);

    protected Task<HttpResponseMessage> PostRawAsync(string url, string body) =>
        Client.PostAsync(new Uri(url, UriKind.Relative), new StringContent(body, Encoding.UTF8, "application/json"));

    protected static string Id(JsonElement call) => call.GetProperty("id").GetString()!;

    protected static string Text(JsonElement element, string property) => element.GetProperty(property).GetString()!;

    protected static async Task<JsonElement> ReadAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.That(response.StatusCode, Is.EqualTo(expected), body);
        return JsonDocument.Parse(body).RootElement;
    }

    protected static async Task<JsonElement> ProblemAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        var problem = await ReadAsync(response, expected);
        Assert.That(response.Content.Headers.ContentType?.MediaType, Is.EqualTo("application/problem+json"));
        return problem;
    }

    private static string Server() =>
        Environment.GetEnvironmentVariable("ConnectionStrings__SlackWater")
        ?? throw new InvalidOperationException("Set ConnectionStrings__SlackWater to a PostgreSQL server.");
}
