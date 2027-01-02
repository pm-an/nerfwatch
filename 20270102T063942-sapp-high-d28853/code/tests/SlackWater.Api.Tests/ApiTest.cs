using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;
using NUnit.Framework;

namespace SlackWater.Api.Tests;

/// <summary>Runs every test against the real API and a database of its own, created empty.</summary>
public abstract class ApiTest
{
    private readonly string database = $"slackwater_test_{Guid.NewGuid():N}";
    private WebApplicationFactory<Program>? factory;
    private string server = string.Empty;

    protected HttpClient Client { get; private set; } = null!;

    private string Connection => new NpgsqlConnectionStringBuilder(server) { Database = database }.ConnectionString;

    [SetUp]
    public async Task StartAsync()
    {
        server = Environment.GetEnvironmentVariable("ConnectionStrings__SlackWater")
            ?? throw new InvalidOperationException("ConnectionStrings__SlackWater must point at a PostgreSQL server.");
        await AdministerAsync($"CREATE DATABASE {database}");
        factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder
            .UseEnvironment("Development")
            .UseSetting("ConnectionStrings:SlackWater", Connection));
        Client = factory.CreateClient();
    }

    [TearDown]
    public async Task StopAsync()
    {
        Client.Dispose();
        if (factory is not null)
        {
            await factory.DisposeAsync();
        }

        NpgsqlConnection.ClearAllPools();
        await AdministerAsync($"DROP DATABASE IF EXISTS {database} WITH (FORCE)");
    }

    protected async Task<long> ScalarAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(Connection);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        return (long)(await command.ExecuteScalarAsync())!;
    }

    protected async Task<JsonNode> ReadAsync(string path)
    {
        using var response = await Client.GetAsync(new Uri(path, UriKind.Relative));
        return await BodyAsync(response);
    }

    protected static async Task<JsonNode> BodyAsync(HttpResponseMessage response) =>
        JsonNode.Parse(await response.Content.ReadAsStringAsync())!;

    protected Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, object body) =>
        Client.SendAsync(new HttpRequestMessage(method, path) { Content = JsonContent.Create(body) });

    protected Task<HttpResponseMessage> SendRawAsync(HttpMethod method, string path, string body, string type = "application/json") =>
        Client.SendAsync(new HttpRequestMessage(method, path) { Content = new StringContent(body, Encoding.UTF8, type) });

    protected async Task<JsonNode> CreateCallAsync(
        string name = "Aurora", string requested = "2027-03-01T10:00:00Z", int stayMinutes = 180, int priority = 1,
        decimal length = 80, decimal draught = 6.4m)
    {
        using var response = await SendAsync(HttpMethod.Post, "/api/calls", new
        {
            vesselName = name,
            length,
            draught,
            needsShorePower = false,
            requestedArrival = requested,
            stayMinutes,
            priority,
        });
        Assert.That((int)response.StatusCode, Is.EqualTo(201), await response.Content.ReadAsStringAsync());
        return await BodyAsync(response);
    }

    protected Task<HttpResponseMessage> PlanAsync(JsonNode call, string berth, string arrival, int revision = 1) =>
        SendAsync(HttpMethod.Put, $"/api/calls/{Id(call)}/plan", new { berth, arrival, expectedRevision = revision });

    protected static string Id(JsonNode call) => (string)call["id"]!;

    private async Task AdministerAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(server);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}
