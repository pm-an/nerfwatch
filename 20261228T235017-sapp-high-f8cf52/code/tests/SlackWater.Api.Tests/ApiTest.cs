using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using NUnit.Framework;
using SlackWater.Infrastructure;

namespace SlackWater.Api.Tests;

/// <summary>Runs the API against its own empty database, which is dropped afterwards.</summary>
[SuppressMessage("Design", "CA1001", Justification = "NUnit ends the host in the tear down.")]
public abstract class ApiTest
{
    private Host _host = null!;

    protected HttpClient Client { get; private set; } = null!;

    [SetUp]
    public void StartApi()
    {
        _host = new Host();
        Client = _host.CreateClient();
    }

    [TearDown]
    public async Task StopApi()
    {
        await using (var scope = _host.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<HarbourDbContext>().Database.EnsureDeletedAsync();
        }

        Client.Dispose();
        await _host.DisposeAsync();
    }

    protected async Task<int> CountAsync(string table)
    {
        await using var connection = new NpgsqlConnection(_host.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"SELECT count(*) FROM {table}", connection);
        return Convert.ToInt32(await command.ExecuteScalarAsync(), System.Globalization.CultureInfo.InvariantCulture);
    }

    protected static object NewCall(
        string name = "Morning Star",
        string requested = "2027-03-01T06:00:00Z",
        double length = 80,
        double draught = 3,
        int stayMinutes = 180,
        int priority = 1) =>
        new
        {
            vesselName = name,
            length,
            draught,
            needsShorePower = false,
            requestedArrival = requested,
            stayMinutes,
            priority,
        };

    protected async Task<JsonElement> CreateCallAsync(object? call = null) =>
        await ReadAsync(await Client.PostAsJsonAsync("/api/calls", call ?? NewCall()), HttpStatusCode.Created);

    protected Task<HttpResponseMessage> PlanAsync(JsonElement call, string berth, string arrival, int revision = 1) =>
        Client.PutAsJsonAsync($"/api/calls/{Id(call)}/plan", new { berth, arrival, expectedRevision = revision });

    protected async Task<JsonElement> GetAsync(string path) =>
        await ReadAsync(await Client.GetAsync(new Uri(path, UriKind.Relative)));

    protected static async Task<JsonElement> ReadAsync(HttpResponseMessage response, HttpStatusCode expected = HttpStatusCode.OK)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.That(response.StatusCode, Is.EqualTo(expected), body);
        return JsonSerializer.Deserialize<JsonElement>(body);
    }

    protected static async Task<JsonElement> ProblemAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        var problem = await ReadAsync(response, expected);
        Assert.That(response.Content.Headers.ContentType?.MediaType, Is.EqualTo("application/problem+json"));
        return problem;
    }

    protected static string[] Texts(params string[] texts) => texts;

    protected static string Id(JsonElement call) => call.GetProperty("id").GetString()!;

    protected static string?[] Strings(JsonElement array, string? property = null) =>
        [.. array.EnumerateArray().Select(item => (property is null ? item : item.GetProperty(property)).GetString())];

    private sealed class Host : WebApplicationFactory<Program>
    {
        public string ConnectionString { get; } = new NpgsqlConnectionStringBuilder(
            Environment.GetEnvironmentVariable("ConnectionStrings__SlackWater"))
        {
            Database = $"slackwater_test_{Guid.NewGuid():N}",
            Pooling = false,
        }.ConnectionString;

        protected override void ConfigureWebHost(IWebHostBuilder builder) =>
            builder.ConfigureAppConfiguration(configuration => configuration.AddInMemoryCollection(
                new Dictionary<string, string?> { ["ConnectionStrings:SlackWater"] = ConnectionString }));
    }
}
