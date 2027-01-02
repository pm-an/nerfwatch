using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace SlackWater.Api.Tests;

/// <summary>Runs the real API on a database of its own. Every test starts with the seed only.</summary>
public abstract class ApiTest
{
    private const string ConnectionVariable = "ConnectionStrings__SlackWater";

    protected static readonly DateTimeOffset Now = new(2027, 2, 20, 12, 0, 0, TimeSpan.Zero);

    private readonly string databaseName = $"slackwater_test_{Guid.NewGuid():N}";
    private WebApplicationFactory<Program> factory = null!;

    protected HttpClient Client { get; private set; } = null!;

    private static NpgsqlConnectionStringBuilder Server => new(
        Environment.GetEnvironmentVariable(ConnectionVariable)
            ?? throw new InvalidOperationException($"The API tests need a PostgreSQL server in {ConnectionVariable}."));

    private string ConnectionString => new NpgsqlConnectionStringBuilder(Server.ConnectionString) { Database = databaseName }.ConnectionString;

    [OneTimeSetUp]
    public async Task StartAsync()
    {
        await ExecuteAsync(Server.ConnectionString, $"CREATE DATABASE {databaseName}");
        factory = new WebApplicationFactory<Program>().WithWebHostBuilder(host => host
            .UseSetting("ConnectionStrings:SlackWater", ConnectionString)
            .UseSetting("Logging:LogLevel:Default", "Warning")
            .ConfigureTestServices(services => services.AddSingleton<TimeProvider>(new FixedTime(Now))));
        Client = factory.CreateClient();
    }

    [OneTimeTearDown]
    public async Task StopAsync()
    {
        Client.Dispose();
        await factory.DisposeAsync();
        NpgsqlConnection.ClearAllPools();
        await ExecuteAsync(Server.ConnectionString, $"DROP DATABASE IF EXISTS {databaseName} WITH (FORCE)");
    }

    [SetUp]
    public Task ResetAsync() => ExecuteAsync("TRUNCATE calls, call_events, outbox_messages, closures");

    protected Task ExecuteAsync(string sql) => ExecuteAsync(ConnectionString, sql);

    protected async Task<long> CountAsync(string table)
    {
        await using var source = NpgsqlDataSource.Create(ConnectionString);
        await using var command = source.CreateCommand($"SELECT count(*) FROM {table}");
        return (long)(await command.ExecuteScalarAsync())!;
    }

    protected async Task<JsonNode> GetAsync(string address)
    {
        using var response = await Client.GetAsync(address);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), await response.Content.ReadAsStringAsync());
        return await ReadAsync(response);
    }

    /// <summary>A ship of 80 metres that waits, with every detail open to change.</summary>
    protected async Task<JsonNode> CreateCallAsync(
        string vesselName = "Aurora",
        string requestedArrival = "2027-03-01T10:00:00Z",
        int stayMinutes = 180,
        double draught = 3,
        double length = 80,
        int priority = 1)
    {
        using var response = await Client.PostAsJsonAsync(
            "/api/calls",
            new { vesselName, length, draught, needsShorePower = false, requestedArrival, stayMinutes, priority });
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created), await response.Content.ReadAsStringAsync());
        return await ReadAsync(response);
    }

    protected Task<HttpResponseMessage> PlanAsync(JsonNode call, string berth, string arrival) =>
        Client.PutAsJsonAsync($"/api/calls/{call["id"]}/plan", new { berth, arrival, expectedRevision = (int)call["revision"]! });

    protected async Task<JsonNode> PlanSuccessfullyAsync(JsonNode call, string berth, string arrival)
    {
        using var response = await PlanAsync(call, berth, arrival);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), await response.Content.ReadAsStringAsync());
        return await ReadAsync(response);
    }

    protected Task<HttpResponseMessage> AddClosureAsync(string from, string to, string reason = "Dredging") =>
        Client.PostAsJsonAsync("/api/closures", new { from, to, reason });

    protected static async Task<JsonNode> ReadAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonNode>())!;

    /// <summary>The items of a list, or one property of each, as one text with commas.</summary>
    protected static string Texts(JsonNode? list, string? property = null) =>
        string.Join(", ", list!.AsArray().Select(item => property is null ? item : item![property]));

    protected static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status, params string[] violations)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.That(response.StatusCode, Is.EqualTo(status), body);
        Assert.That(response.Content.Headers.ContentType?.MediaType, Is.EqualTo("application/problem+json"));
        var problem = JsonSerializer.Deserialize<JsonNode>(body)!;
        Assert.That((int?)problem["status"], Is.EqualTo((int)status));
        Assert.That(problem["violations"]?.AsArray().Select(code => (string?)code) ?? [], Is.EquivalentTo(violations));
    }

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var source = NpgsqlDataSource.Create(connectionString);
        await using var command = source.CreateCommand(sql);
        await command.ExecuteNonQueryAsync();
    }

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
