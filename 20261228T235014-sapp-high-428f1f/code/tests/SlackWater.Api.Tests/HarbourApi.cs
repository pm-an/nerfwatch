using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace SlackWater.Api.Tests;

/// <summary>The API on a database of its own, reached over HTTP only.</summary>
internal sealed class HarbourApi : IAsyncDisposable
{
    private const string ConnectionSetting = "ConnectionStrings:SlackWater";

    private readonly string databaseName = $"slackwater_test_{Guid.NewGuid():N}";
    private readonly WebApplicationFactory<Program> factory;

    private HarbourApi()
    {
        ConnectionString = new NpgsqlConnectionStringBuilder(ServerConnectionString) { Database = databaseName }.ConnectionString;
        factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(host => host.UseSetting(ConnectionSetting, ConnectionString));
    }

    public string ConnectionString { get; }

    public HttpClient Client { get; private set; } = new();

    private static string ServerConnectionString =>
        Environment.GetEnvironmentVariable("ConnectionStrings__SlackWater")
        ?? throw new InvalidOperationException("Set ConnectionStrings__SlackWater to run the API tests.");

    public static async Task<HarbourApi> StartAsync()
    {
        var api = new HarbourApi();
        await ExecuteAsync(ServerConnectionString, $"CREATE DATABASE {api.databaseName}");
        api.Client.Dispose();
        api.Client = api.factory.CreateClient();
        return api;
    }

    public async Task ClearAsync() => await ExecuteAsync(
        ConnectionString,
        "TRUNCATE calls, call_events, closures, outbox_messages; DELETE FROM harbour_rules WHERE valid_from > '2027-01-01'");

    public async Task<long> CountAsync(string table)
    {
        await using var source = NpgsqlDataSource.Create(ConnectionString);
        await using var command = source.CreateCommand($"SELECT count(*) FROM {table}");
        return (long)(await command.ExecuteScalarAsync())!;
    }

    public async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, object? body = null)
    {
        using var request = new HttpRequestMessage(method, path) { Content = body is null ? null : JsonContent.Create(body) };
        return await Client.SendAsync(request);
    }

    public async Task<HttpResponseMessage> SendRawAsync(HttpMethod method, string path, string json)
    {
        using var request = new HttpRequestMessage(method, path)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        };
        return await Client.SendAsync(request);
    }

    public async Task<JsonElement> GetAsync(string path) => await ReadAsync(await SendAsync(HttpMethod.Get, path));

    public async Task<JsonElement> CreateCallAsync(
        string vesselName = "Aurora",
        string requestedArrival = "2027-03-01T10:00:00Z",
        int stayMinutes = 180,
        decimal length = 80,
        decimal draught = 6.4m,
        bool needsShorePower = false,
        int priority = 1) =>
        await ReadAsync(await SendAsync(HttpMethod.Post, "/api/calls", new
        {
            vesselName,
            length,
            draught,
            needsShorePower,
            requestedArrival,
            stayMinutes,
            priority,
        }));

    public Task<HttpResponseMessage> PlanAsync(JsonElement call, string berth, string arrival) =>
        SendAsync(HttpMethod.Put, $"/api/calls/{call.Id()}/plan", new { berth, arrival, expectedRevision = call.Revision() });

    public static async Task<JsonElement> ReadAsync(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.That(response.IsSuccessStatusCode, Is.True, () => $"{response.StatusCode}: {text}");
        return JsonElement.Parse(text);
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await factory.DisposeAsync();
        await using (var connection = new NpgsqlConnection(ConnectionString))
        {
            NpgsqlConnection.ClearPool(connection);
        }

        await ExecuteAsync(ServerConnectionString, $"DROP DATABASE {databaseName} WITH (FORCE)");
    }

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var source = NpgsqlDataSource.Create(connectionString);
        await using var command = source.CreateCommand(sql);
        await command.ExecuteNonQueryAsync();
    }
}
