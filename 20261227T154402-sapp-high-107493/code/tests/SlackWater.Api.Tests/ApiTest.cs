using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using NUnit.Framework;
using SlackWater.Application.Calls;
using SlackWater.Infrastructure;

[assembly: Parallelizable(ParallelScope.Fixtures)]

namespace SlackWater.Api.Tests;

/// <summary>Runs the API against its own empty database, which is dropped after the test.</summary>
public abstract class ApiTest
{
    protected static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private const string DatabasePrefix = "slackwater_test_";

    private WebApplicationFactory<Program> factory = null!;

    protected HttpClient Client { get; private set; } = null!;

    [SetUp]
    public void StartApi()
    {
        var server = Environment.GetEnvironmentVariable("ConnectionStrings__SlackWater")
            ?? throw new InvalidOperationException("ConnectionStrings__SlackWater is not set.");
        var database = new NpgsqlConnectionStringBuilder(server)
        {
            Database = $"{DatabasePrefix}{Guid.NewGuid():N}",
            Pooling = false,
        };
        factory = new WebApplicationFactory<Program>().WithWebHostBuilder(
            builder => builder.UseSetting("ConnectionStrings:SlackWater", database.ConnectionString));
        Client = factory.CreateClient();

        using var scope = factory.Services.CreateScope();
        var used = scope.ServiceProvider.GetRequiredService<SlackWaterDbContext>().Database.GetDbConnection().Database;
        Assert.That(used, Is.EqualTo(database.Database), "The test would otherwise drop a database that is not its own.");
    }

    [TearDown]
    public async Task StopApi()
    {
        await QueryAsync(async db =>
            db.Database.GetDbConnection().Database.StartsWith(DatabasePrefix, StringComparison.Ordinal)
                && await db.Database.EnsureDeletedAsync());
        Client.Dispose();
        await factory.DisposeAsync();
    }

    protected async Task<T> QueryAsync<T>(Func<SlackWaterDbContext, Task<T>> query)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<SlackWaterDbContext>());
    }

    protected static object NewCall(
        string vesselName = "Tern",
        string requested = "2027-03-01T10:00:00Z",
        int stayMinutes = 180,
        decimal length = 80,
        decimal draught = 6.4m,
        int priority = 1) =>
        new { vesselName, length, draught, needsShorePower = false, requestedArrival = requested, stayMinutes, priority };

    protected async Task<CallResponse> CreateCallAsync(object? call = null) =>
        await ReadAsync<CallResponse>(await Client.PostAsJsonAsync("/api/calls", call ?? NewCall()), HttpStatusCode.Created);

    protected Task<HttpResponseMessage> PlanAsync(CallResponse call, string berth, string arrival) =>
        Client.PutAsJsonAsync($"/api/calls/{call.Id}/plan", new { berth, arrival, expectedRevision = call.Revision });

    protected async Task<CallResponse> PlannedAsync(CallResponse call, string berth, string arrival) =>
        await ReadAsync<CallResponse>(await PlanAsync(call, berth, arrival));

    protected Task<HttpResponseMessage> PostJsonAsync(string url, string body) =>
        Client.PostAsync(url, new StringContent(body, Encoding.UTF8, "application/json"));

    protected static async Task<T> ReadAsync<T>(HttpResponseMessage response, HttpStatusCode expected = HttpStatusCode.OK)
    {
        Assert.That(response.StatusCode, Is.EqualTo(expected), await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<T>(Json))!;
    }

    protected static async Task<JsonElement> ProblemAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(expected), body);
            Assert.That(response.Content.Headers.ContentType?.MediaType, Is.EqualTo("application/problem+json"), body);
        });
        var problem = JsonSerializer.Deserialize<JsonElement>(body);
        Assert.That(problem.GetProperty("status").GetInt32(), Is.EqualTo((int)expected));
        return problem;
    }

    protected static IEnumerable<string?> Violations(JsonElement problem) =>
        problem.GetProperty("violations").EnumerateArray().Select(code => code.GetString());
}
