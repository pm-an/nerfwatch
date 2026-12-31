using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;
using NUnit.Framework;

namespace SlackWater.Api.Tests;

/// <summary>The API over its own new database, which starts with the seed and is dropped afterwards.</summary>
internal sealed class Api : IAsyncDisposable
{
    private readonly string _server = Environment.GetEnvironmentVariable("ConnectionStrings__SlackWater")
        ?? throw new InvalidOperationException("ConnectionStrings__SlackWater names the PostgreSQL server to test against.");

    private readonly string _database = $"slackwater-test-{Guid.NewGuid():N}";
    private WebApplicationFactory<Program>? _factory;

    public HttpClient Client { get; private set; } = null!;

    private string ConnectionString => new NpgsqlConnectionStringBuilder(_server) { Database = _database }.ConnectionString;

    public async Task StartAsync()
    {
        await ExecuteAsync(_server, $"CREATE DATABASE \"{_database}\"");
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(
            builder => builder.UseSetting("ConnectionStrings:SlackWater", ConnectionString));
        Client = _factory.CreateClient();
    }

    /// <summary>Removes everything the tests added, so that each starts from the seed.</summary>
    public Task ResetAsync() => ExecuteAsync(ConnectionString, "TRUNCATE calls, call_events, closures, outbox_messages");

    public async Task<long> CountAsync(string table)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"SELECT count(*) FROM {table}", connection);
        return (long)(await command.ExecuteScalarAsync())!;
    }

    public async Task<JsonElement> CreateCallAsync(
        string requested = "2027-03-01T10:00:00Z", int stayMinutes = 180, double draught = 6.4, int priority = 1, string name = "Tern")
    {
        var response = await Client.PostAsJsonAsync("/api/calls", new
        {
            vesselName = name,
            length = 80,
            draught,
            needsShorePower = false,
            requestedArrival = requested,
            stayMinutes,
            priority,
        });
        return await ReadAsync(response, HttpStatusCode.Created);
    }

    public Task<HttpResponseMessage> PlanAsync(JsonElement call, string berth, string arrival, int? revision = null) =>
        Client.PutAsJsonAsync(
            $"/api/calls/{Id(call)}/plan",
            new { berth, arrival, expectedRevision = revision ?? call.GetProperty("revision").GetInt32() });

    public async Task<JsonElement> GetAsync(string url) => await ReadAsync(await Client.GetAsync(new Uri(url, UriKind.Relative)));

    public static string Id(JsonElement call) => call.GetProperty("id").GetString()!;

    public static async Task<JsonElement> ReadAsync(HttpResponseMessage response, HttpStatusCode expected = HttpStatusCode.OK)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.That(response.StatusCode, Is.EqualTo(expected), body);
        return JsonDocument.Parse(body).RootElement.Clone();
    }

    public static async Task<JsonElement> ProblemAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        var problem = await ReadAsync(response, expected);
        Assert.That(response.Content.Headers.ContentType?.MediaType, Is.EqualTo("application/problem+json"));
        return problem;
    }

    public async ValueTask DisposeAsync()
    {
        if (_factory is not null)
        {
            await _factory.DisposeAsync();
        }

        NpgsqlConnection.ClearAllPools();
        await ExecuteAsync(_server, $"DROP DATABASE IF EXISTS \"{_database}\" WITH (FORCE)");
    }

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}

public abstract class ApiTest
{
    private protected Api Api { get; } = new();

    [OneTimeSetUp]
    public Task StartAsync() => Api.StartAsync();

    [SetUp]
    public Task ResetAsync() => Api.ResetAsync();

    [OneTimeTearDown]
    public async Task StopAsync() => await Api.DisposeAsync();
}
