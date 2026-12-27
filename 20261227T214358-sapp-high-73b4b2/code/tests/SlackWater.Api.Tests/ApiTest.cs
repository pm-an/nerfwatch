using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;
using NUnit.Framework;

namespace SlackWater.Api.Tests;

/// <summary>Runs the API against its own freshly seeded database.</summary>
public abstract class ApiTest : IDisposable
{
    protected const string Board = "/api/board?from=2027-03-01T00:00:00Z&to=2027-03-03T00:00:00Z";

    private static readonly string Server = Environment.GetEnvironmentVariable("ConnectionStrings__SlackWater")
        ?? throw new InvalidOperationException("The tests need ConnectionStrings__SlackWater.");

    private ApiFactory? factory;
    private string database = string.Empty;

    protected HttpClient Client { get; private set; } = null!;

    [SetUp]
    public void Start()
    {
        database = $"slackwater_test_{Guid.NewGuid():N}";
        factory = new ApiFactory(DatabaseConnection());
        Client = factory.CreateClient();
    }

    [TearDown]
    public async Task Stop()
    {
        Dispose();
        await ExecuteAsync(Server, $"DROP DATABASE \"{database}\" WITH (FORCE)");
    }

    public void Dispose()
    {
        Client?.Dispose();
        factory?.Dispose();
        GC.SuppressFinalize(this);
    }

    private string DatabaseConnection() =>
        new NpgsqlConnectionStringBuilder(Server) { Database = database, Pooling = false }.ConnectionString;

    protected async Task<long> CountAsync(string table)
    {
        await using var connection = new NpgsqlConnection(DatabaseConnection());
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"SELECT count(*) FROM {table}", connection);
        return (long)(await command.ExecuteScalarAsync())!;
    }

    protected async Task<JsonNode> GetAsync(string path) => await ReadAsync(await Client.GetAsync(path), HttpStatusCode.OK);

    protected static async Task<JsonNode> ReadAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.That(response.StatusCode, Is.EqualTo(expected), body);
        if ((int)expected >= 400)
        {
            Assert.That(response.Content.Headers.ContentType?.MediaType, Is.EqualTo("application/problem+json"));
        }

        return JsonNode.Parse(body)!;
    }

    protected Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, string body) =>
        Client.SendAsync(new HttpRequestMessage(method, path) { Content = new StringContent(body, Encoding.UTF8, "application/json") });

    protected async Task<JsonNode> CreateAsync(
        string requested = "2027-03-01T06:00:00Z", int stayMinutes = 180, double draught = 4, string name = "Tern", int priority = 1) =>
        await ReadAsync(
            await Client.PostAsJsonAsync("/api/calls", new
            {
                vesselName = name,
                length = 80,
                draught,
                needsShorePower = false,
                requestedArrival = requested,
                stayMinutes,
                priority,
            }),
            HttpStatusCode.Created);

    protected Task<HttpResponseMessage> PlanAsync(JsonNode call, string berth, string arrival, int? revision = null) =>
        Client.PutAsJsonAsync(
            $"/api/calls/{Id(call)}/plan",
            new { berth, arrival, expectedRevision = revision ?? call["revision"]!.GetValue<int>() });

    protected async Task<JsonNode> PlannedAsync(JsonNode call, string berth, string arrival) =>
        await ReadAsync(await PlanAsync(call, berth, arrival), HttpStatusCode.OK);

    protected static string Id(JsonNode call) => call["id"]!.GetValue<string>();

    protected static string Text(JsonNode? node) => node!.GetValue<string>();

    protected static string[] Texts(JsonNode array, string property) =>
        [.. array.AsArray().Select(item => Text(item![property]))];

    protected static string[] Violations(JsonNode problem) =>
        problem["violations"].Deserialize<string[]>()!;

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    private sealed class ApiFactory(string connectionString) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder) =>
            builder.UseSetting("ConnectionStrings:SlackWater", connectionString);
    }
}
