using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace SlackWater.Api.Tests;

/// <summary>The real API on its own new database.</summary>
internal sealed class HarbourApi : WebApplicationFactory<Program>
{
    private const string ConnectionVariable = "ConnectionStrings__SlackWater";

    private readonly NpgsqlConnectionStringBuilder _server = new(
        Environment.GetEnvironmentVariable(ConnectionVariable)
        ?? throw new InvalidOperationException($"Set {ConnectionVariable} to a PostgreSQL server."));

    private readonly string _database = $"slackwater_test_{Guid.NewGuid():N}";
    private HttpClient? _client;

    public HttpClient Client => _client ??= CreateClient();

    private string ConnectionString =>
        new NpgsqlConnectionStringBuilder(_server.ConnectionString) { Database = _database }.ConnectionString;

    public static async Task<HarbourApi> StartAsync()
    {
        var api = new HarbourApi();
        await ExecuteAsync(api._server.ConnectionString, $"CREATE DATABASE {api._database}");
        _ = api.Client;
        return api;
    }

    public Task ClearAsync() => ExecuteAsync(ConnectionString, "TRUNCATE calls, closures, call_events, outbox_messages");

    public Task ExecuteAsync(string sql) => ExecuteAsync(ConnectionString, sql);

    public async Task<long> CountAsync(string table)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"SELECT count(*) FROM {table}", connection);
        return (long)(await command.ExecuteScalarAsync())!;
    }

    public async Task<JsonElement> CreateCallAsync(
        string vessel = "Aurora", string arrival = "2027-03-01T08:00:00Z", int stay = 180, double draught = 3, double length = 80, int priority = 1)
    {
        var response = await Client.PostAsJsonAsync("/api/calls", new
        {
            vesselName = vessel,
            length,
            draught,
            needsShorePower = false,
            requestedArrival = arrival,
            stayMinutes = stay,
            priority,
        });
        return await response.ReadAsync(201);
    }

    public Task<HttpResponseMessage> PlanAsync(JsonElement call, string berth, string arrival, int? revision = null) =>
        Client.PutAsJsonAsync(
            $"/api/calls/{call.Id()}/plan",
            new { berth, arrival, expectedRevision = revision ?? call.GetProperty("revision").GetInt32() });

    public Task<HttpResponseMessage> CancelAsync(JsonElement call) =>
        Client.PostAsJsonAsync($"/api/calls/{call.Id()}/cancel", new { expectedRevision = call.GetProperty("revision").GetInt32() });

    public Task<HttpResponseMessage> CloseAsync(string from, string to, string reason = "Dredging") =>
        Client.PostAsJsonAsync("/api/closures", new { from, to, reason });

    public Task<HttpResponseMessage> SaveDayPlanAsync(params object[] stays) => Client.PutAsJsonAsync("/api/day-plan", new { stays });

    public async Task<JsonElement> GetBoardAsync(string from = "2027-03-01T00:00:00Z", string to = "2027-03-03T00:00:00Z") =>
        await (await Client.GetAsync(new Uri($"/api/board?from={from}&to={to}", UriKind.Relative))).ReadAsync(200);

    public async Task<JsonElement> GetAsync(string path) =>
        await (await Client.GetAsync(new Uri(path, UriKind.Relative))).ReadAsync(200);

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        NpgsqlConnection.ClearAllPools();
        await ExecuteAsync(_server.ConnectionString, $"DROP DATABASE {_database} WITH (FORCE)");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseSetting("ConnectionStrings:SlackWater", ConnectionString);

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}
