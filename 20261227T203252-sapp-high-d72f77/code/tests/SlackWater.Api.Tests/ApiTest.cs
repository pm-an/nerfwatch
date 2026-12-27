using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;
using NUnit.Framework;

namespace SlackWater.Api.Tests;

/// <summary>Runs the API against a database of its own, created empty for every test.</summary>
[Parallelizable(ParallelScope.Fixtures)]
public abstract class ApiTest
{
    private WebApplicationFactory<Program>? factory;
    private NpgsqlConnectionStringBuilder database = new();

    protected HttpClient Client { get; private set; } = new();

    [SetUp]
    public async Task StartAsync()
    {
        var server = Environment.GetEnvironmentVariable("ConnectionStrings__SlackWater")
            ?? throw new InvalidOperationException("ConnectionStrings__SlackWater is not set.");
        database = new NpgsqlConnectionStringBuilder(server) { Database = $"slackwater_test_{Guid.NewGuid():N}", Pooling = false };
        await AdministerAsync($"CREATE DATABASE {database.Database}");
        factory = new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
            host.UseSetting("ConnectionStrings:SlackWater", database.ConnectionString));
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

        await AdministerAsync($"DROP DATABASE {database.Database} WITH (FORCE)");
    }

    protected async Task<long> CountAsync(string table)
    {
        await using var connection = new NpgsqlConnection(database.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"SELECT count(*) FROM {table}", connection);
        return (long)(await command.ExecuteScalarAsync())!;
    }

    protected static DateTimeOffset At(int day, int hour, int minute = 0) => new(2027, 3, day, hour, minute, 0, TimeSpan.Zero);

    protected static object Ship(
        DateTimeOffset requested,
        string name = "Morning Star",
        double draught = 3,
        int stayMinutes = 180,
        int priority = 1,
        double length = 80) => new
        {
            vesselName = name,
            length,
            draught,
            needsShorePower = false,
            requestedArrival = requested,
            stayMinutes,
            priority,
        };

    protected async Task<JsonElement> CreateAsync(object ship) => await ReadAsync(await Client.PostAsJsonAsync("/api/calls", ship), HttpStatusCode.Created);

    protected async Task<HttpResponseMessage> PlanAsync(JsonElement call, string berth, DateTimeOffset arrival, int? revision = null) =>
        await Client.PutAsJsonAsync(
            $"/api/calls/{Id(call)}/plan",
            new { berth, arrival, expectedRevision = revision ?? call.GetProperty("revision").GetInt32() });

    protected async Task<JsonElement> GetAsync(string path) => await ReadAsync(await Client.GetAsync(new Uri(path, UriKind.Relative)));

    protected async Task<HttpResponseMessage> SendJsonAsync(HttpMethod method, string path, string body, string mediaType = "application/json")
    {
        using var request = new HttpRequestMessage(method, path) { Content = new StringContent(body, Encoding.UTF8, mediaType) };
        return await Client.SendAsync(request);
    }

    protected static string Id(JsonElement call) => call.GetProperty("id").GetString()!;

    protected static string? Text(JsonElement element, string property) => element.GetProperty(property).GetString();

    protected static async Task<JsonElement> ReadAsync(HttpResponseMessage response, HttpStatusCode expected = HttpStatusCode.OK)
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

    private async Task AdministerAsync(string sql)
    {
        var maintenance = new NpgsqlConnectionStringBuilder(database.ConnectionString) { Database = "postgres" };
        await using var connection = new NpgsqlConnection(maintenance.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}
