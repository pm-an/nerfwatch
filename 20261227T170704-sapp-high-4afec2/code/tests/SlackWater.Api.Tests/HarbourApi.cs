using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace SlackWater.Api.Tests;

/// <summary>The real API on a database of its own, spoken to over HTTP.</summary>
internal sealed class HarbourApi : IAsyncDisposable
{
    private const string ConnectionVariable = "ConnectionStrings__SlackWater";

    private readonly string server;
    private readonly string database = $"slackwater_test_{Guid.NewGuid():N}";
    private WebApplicationFactory<Program> factory;

    private HarbourApi()
    {
        server = Environment.GetEnvironmentVariable(ConnectionVariable)
            ?? throw new InvalidOperationException($"Set {ConnectionVariable} to a PostgreSQL server for the tests.");
        ConnectionString = new NpgsqlConnectionStringBuilder(server) { Database = database, MaxPoolSize = 20 }.ConnectionString;
        factory = CreateFactory();
    }

    public string ConnectionString { get; }

    public HttpClient Client { get; private set; } = new();

    public static async Task<HarbourApi> StartAsync()
    {
        var api = new HarbourApi();
        await ExecuteAsync(api.server, $"CREATE DATABASE {api.database}");
        api.Client = api.factory.CreateClient();
        return api;
    }

    public async Task RestartAsync()
    {
        await factory.DisposeAsync();
        factory = CreateFactory();
        Client = factory.CreateClient();
    }

    public async Task<JsonNode> CreateCallAsync(object? changes = null)
    {
        var answer = await Client.PostAsync("api/calls", Body(NewCall(changes)));
        Assert.That(answer.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        return await ReadAsync(answer);
    }

    public Task<HttpResponseMessage> PlanAsync(JsonNode call, string berth, string arrival, int? revision = null) =>
        Client.PutAsJsonAsync(
            $"api/calls/{call["id"]}/plan",
            new { berth, arrival, expectedRevision = revision ?? call["revision"]!.GetValue<int>() });

    public async Task<JsonNode> CreatePlannedAsync(string berth, string arrival, object? changes = null)
    {
        var answer = await PlanAsync(await CreateCallAsync(changes), berth, arrival);
        Assert.That(answer.StatusCode, Is.EqualTo(HttpStatusCode.OK), await answer.Content.ReadAsStringAsync());
        return await ReadAsync(answer);
    }

    public Task<HttpResponseMessage> CloseAsync(string from, string to, string reason = "Fog") =>
        Client.PostAsJsonAsync("api/closures", new { from, to, reason });

    public async Task<JsonNode> GetAsync(string address)
    {
        var answer = await Client.GetAsync(address);
        Assert.That(answer.StatusCode, Is.EqualTo(HttpStatusCode.OK), await answer.Content.ReadAsStringAsync());
        return await ReadAsync(answer);
    }

    public Task<JsonNode> GetBoardAsync(string from = "2027-03-01T00:00:00Z", string to = "2027-03-03T00:00:00Z") =>
        GetAsync($"api/board?from={Uri.EscapeDataString(from)}&to={Uri.EscapeDataString(to)}");

    /// <summary>The kinds of the events of a call, newest first.</summary>
    public async Task<string> HistoryAsync(JsonNode call) => Listed(await GetAsync($"api/calls/{call["id"]}/history"), "kind");

    public Task ExecuteAsync(string sql) => ExecuteAsync(ConnectionString, sql);

    public async Task<long> CountAsync(string table)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"SELECT count(*) FROM {table}", connection);
        return Convert.ToInt64(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture);
    }

    public async ValueTask DisposeAsync()
    {
        await factory.DisposeAsync();
        Client.Dispose();
        await ExecuteAsync(server, $"DROP DATABASE IF EXISTS {database} WITH (FORCE)");
    }

    /// <summary>The body of a valid new call, with some fields replaced.</summary>
    public static JsonObject NewCall(object? changes = null)
    {
        var call = new JsonObject
        {
            ["vesselName"] = "Aurora",
            ["length"] = 80,
            ["draught"] = 3,
            ["needsShorePower"] = false,
            ["requestedArrival"] = "2027-03-01T10:00:00Z",
            ["stayMinutes"] = 180,
        };
        foreach (var (name, value) in JsonSerializer.SerializeToNode(changes ?? new { })!.AsObject().ToArray())
        {
            call[name] = value?.DeepClone();
        }

        return call;
    }

    public static StringContent Body(JsonNode body) => Body(body.ToJsonString());

    public static StringContent Body(string json) => new(json, Encoding.UTF8, "application/json");

    public static async Task<JsonNode> ReadAsync(HttpResponseMessage answer) =>
        JsonNode.Parse(await answer.Content.ReadAsStringAsync())!;

    /// <summary>The broken rules in alphabetical order.</summary>
    public static async Task<string> ViolationsAsync(HttpResponseMessage answer) =>
        string.Join(", ", (await ReadAsync(answer))["violations"].Deserialize<string[]>()!.Order(StringComparer.Ordinal));

    /// <summary>One text field of every item of a list.</summary>
    public static string Listed(JsonNode? items, string field) =>
        string.Join(", ", items!.AsArray().Select(item => item![field]!.GetValue<string>()));

    private WebApplicationFactory<Program> CreateFactory() =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
        {
            host.UseSetting("ConnectionStrings:SlackWater", ConnectionString);
            host.UseSetting("Logging:LogLevel:Default", "Warning");
        });

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}
