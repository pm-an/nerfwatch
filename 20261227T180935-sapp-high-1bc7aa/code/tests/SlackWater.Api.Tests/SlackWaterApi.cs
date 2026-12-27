using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;

namespace SlackWater.Api.Tests;

/// <summary>The real API on a database of its own, which is dropped afterwards.</summary>
internal sealed class SlackWaterApi : WebApplicationFactory<Program>
{
    private const string ConnectionVariable = "ConnectionStrings__SlackWater";

    private readonly string _server = Environment.GetEnvironmentVariable(ConnectionVariable)
        ?? throw new InvalidOperationException($"Set {ConnectionVariable} to a PostgreSQL server.");

    private readonly string _database = $"test_{Guid.NewGuid():N}";

    public SlackWaterApi()
    {
        ExecuteOnServer($"CREATE DATABASE {_database}");
        Client = CreateClient();
    }

    public static DateTimeOffset Now { get; } = new(2027, 2, 28, 12, 0, 0, TimeSpan.Zero);

    public HttpClient Client { get; }

    public async Task<JsonNode> CreateCallAsync(
        string requested = "2027-03-01T08:00:00Z", int stay = 120, decimal length = 80, decimal draught = 3, int priority = 1, string name = "Meridian")
    {
        var body = new { vesselName = name, length, draught, needsShorePower = false, requestedArrival = requested, stayMinutes = stay, priority };
        return await ReadAsync(await Client.PostAsJsonAsync("/api/calls", body), HttpStatusCode.Created);
    }

    public Task<HttpResponseMessage> PlanAsync(JsonNode call, string berth, string arrival, int? revision = null) =>
        Client.PutAsJsonAsync($"/api/calls/{call["id"]}/plan", new { berth, arrival, expectedRevision = revision ?? (int)call["revision"]! });

    public async Task<JsonNode> CreatePlannedCallAsync(string berth, string arrival, int stay = 120) =>
        await ReadAsync(await PlanAsync(await CreateCallAsync(arrival, stay), berth, arrival));

    public async Task<JsonNode> GetAsync(string path) => await ReadAsync(await Client.GetAsync(path));

    public static async Task<JsonNode> ReadAsync(HttpResponseMessage response, HttpStatusCode expected = HttpStatusCode.OK)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.That(response.StatusCode, Is.EqualTo(expected), text);
        return JsonNode.Parse(text)!;
    }

    public static async Task<JsonNode> ReadProblemAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        var problem = await ReadAsync(response, expected);
        Assert.That(response.Content.Headers.ContentType?.MediaType, Is.EqualTo("application/problem+json"));
        Assert.That((int)problem["status"]!, Is.EqualTo((int)expected));
        return problem;
    }

    public async Task<long> CountAsync(string table)
    {
        await using var connection = new NpgsqlConnection(ConnectionTo(_database));
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"SELECT count(*) FROM {table}", connection);
        return (long)(await command.ExecuteScalarAsync())!;
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        ExecuteOnServer($"DROP DATABASE {_database} WITH (FORCE)");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:SlackWater", ConnectionTo(_database));
        builder.ConfigureTestServices(services => services.Replace(ServiceDescriptor.Singleton<TimeProvider>(new StoppedClock())));
    }

    private string ConnectionTo(string database) =>
        new NpgsqlConnectionStringBuilder(_server) { Database = database, Pooling = database == _database }.ConnectionString;

    private void ExecuteOnServer(string sql)
    {
        using var connection = new NpgsqlConnection(ConnectionTo("postgres"));
        connection.Open();
        using var command = new NpgsqlCommand(sql, connection);
        command.ExecuteNonQuery();
    }

    private sealed class StoppedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
