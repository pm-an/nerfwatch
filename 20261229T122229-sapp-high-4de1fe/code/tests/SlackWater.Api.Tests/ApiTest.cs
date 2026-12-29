using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using NUnit.Framework;
using SlackWater.Application.Data;

namespace SlackWater.Api.Tests;

/// <summary>Runs each test against a new database, which the application migrates and seeds itself.</summary>
public abstract class ApiTest
{
    private string _database = "";
    private string _server = "";
    private WebApplicationFactory<Program> _factory = null!;

    protected HttpClient Client { get; private set; } = null!;

    [SetUp]
    public async Task StartAsync()
    {
        _server = Environment.GetEnvironmentVariable("ConnectionStrings__SlackWater")
            ?? throw new InvalidOperationException("Tests need ConnectionStrings__SlackWater.");
        _database = $"slackwater_test_{Guid.NewGuid():N}";
        await OnServerAsync($"CREATE DATABASE {_database}");

        var connection = new NpgsqlConnectionStringBuilder(_server) { Database = _database }.ConnectionString;
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(
            builder => builder.UseSetting("ConnectionStrings:SlackWater", connection));
        Client = _factory.CreateClient();
    }

    [TearDown]
    public async Task StopAsync()
    {
        Client.Dispose();
        await _factory.DisposeAsync();
        NpgsqlConnection.ClearAllPools();
        await OnServerAsync($"DROP DATABASE {_database} WITH (FORCE)");
    }

    protected async Task<(int Events, int Messages)> JournalAsync()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<IHarbourStore>();
        return (await store.Events.CountAsync(), await store.Outbox.CountAsync());
    }

    protected async Task<JsonNode> CreateCallAsync(
        string vessel = "Tern", string requested = "2027-03-01T10:00:00Z", int stayMinutes = 180, double draught = 6.4)
    {
        var body = new { vesselName = vessel, length = 80, draught, needsShorePower = false, requestedArrival = requested, stayMinutes };
        return await ReadAsync(await Client.PostAsJsonAsync("/api/calls", body), HttpStatusCode.Created);
    }

    protected Task<HttpResponseMessage> PlanAsync(JsonNode call, string berth, string arrival, int revision = 1) =>
        Client.PutAsJsonAsync($"/api/calls/{Id(call)}/plan", new { berth, arrival, expectedRevision = revision });

    protected async Task<JsonNode> GetAsync(string path) => await ReadAsync(await Client.GetAsync(path), HttpStatusCode.OK);

    protected static string Id(JsonNode call) => (string)call["id"]!;

    protected static async Task<JsonNode> ReadAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.That(response.StatusCode, Is.EqualTo(expected), text);
        return JsonNode.Parse(text)!;
    }

    protected static async Task<JsonNode> ProblemAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        var problem = await ReadAsync(response, expected);
        Assert.That(response.Content.Headers.ContentType?.MediaType, Is.EqualTo("application/problem+json"));
        return problem;
    }

    private async Task OnServerAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(_server);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}
