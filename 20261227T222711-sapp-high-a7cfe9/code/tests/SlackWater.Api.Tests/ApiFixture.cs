using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using NUnit.Framework;
using SlackWater.Infrastructure;

namespace SlackWater.Api.Tests;

/// <summary>Runs the API against a new database of its own, seeded and dropped again, for each test.</summary>
public abstract class ApiFixture
{
    private WebApplicationFactory<Program> _factory = null!;

    protected HttpClient Client { get; private set; } = null!;

    [SetUp]
    public void Start()
    {
        var configured = Environment.GetEnvironmentVariable("ConnectionStrings__SlackWater")
            ?? throw new InvalidOperationException("Set ConnectionStrings__SlackWater to run these tests.");
        var connection = new NpgsqlConnectionStringBuilder(configured) { Database = $"test_{Guid.NewGuid():N}" };
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(
            host => host.UseSetting("ConnectionStrings:SlackWater", connection.ConnectionString));
        Client = _factory.CreateClient();
    }

    [TearDown]
    public async Task Stop()
    {
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<HarbourDbContext>().Database.EnsureDeletedAsync();
        }

        Client.Dispose();
        await _factory.DisposeAsync();
    }

    protected async Task<long> CountAsync(FormattableString query)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HarbourDbContext>();
        return await db.Database.SqlQuery<long>(query).SingleAsync();
    }

    protected static object NewCall(
        string requested = "2027-03-01T08:00:00Z", int stayMinutes = 120, decimal draught = 3, string name = "Aurora") => new
        {
            vesselName = name,
            length = 80,
            draught,
            needsShorePower = false,
            requestedArrival = requested,
            stayMinutes,
        };

    protected async Task<JsonElement> CreateAsync(object? call = null) =>
        await ReadAsync(await Client.PostAsJsonAsync("/api/calls", call ?? NewCall()), HttpStatusCode.Created);

    protected Task<HttpResponseMessage> PlanAsync(JsonElement call, string berth, string arrival, int? revision = null) =>
        Client.PutAsJsonAsync(
            $"/api/calls/{Id(call)}/plan",
            new { berth, arrival, expectedRevision = revision ?? call.GetProperty("revision").GetInt32() });

    protected async Task<JsonElement> GetAsync(string url) =>
        await ReadAsync(await Client.GetAsync(new Uri(url, UriKind.Relative)), HttpStatusCode.OK);

    protected Task<HttpResponseMessage> SendJsonAsync(HttpMethod method, string url, string body) =>
        Client.SendAsync(new HttpRequestMessage(method, url)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        });

    protected static string Id(JsonElement element) => element.GetProperty("id").GetString()!;

    protected static string Text(JsonElement element, string name) => element.GetProperty(name).GetString()!;

    protected static async Task<JsonElement> ReadAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.That(response.StatusCode, Is.EqualTo(expected), body);
        if ((int)expected >= 400)
        {
            Assert.That(response.Content.Headers.ContentType?.MediaType, Is.EqualTo("application/problem+json"), body);
        }

        return JsonSerializer.Deserialize<JsonElement>(body);
    }

    protected static IEnumerable<string> Violations(JsonElement problem) =>
        problem.GetProperty("violations").EnumerateArray().Select(code => code.GetString()!);
}
