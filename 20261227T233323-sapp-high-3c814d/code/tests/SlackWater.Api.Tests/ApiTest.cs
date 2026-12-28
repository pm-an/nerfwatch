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
using SlackWater.Application.Board;
using SlackWater.Application.Common;
using SlackWater.Infrastructure;

namespace SlackWater.Api.Tests;

/// <summary>Each test gets the API on a database of its own, on the configured server.</summary>
public abstract class ApiTest
{
    private const string ConnectionVariable = "ConnectionStrings__SlackWater";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private WebApplicationFactory<Program> _factory = null!;

    protected HttpClient Client { get; private set; } = null!;

    [SetUp]
    public void StartApi()
    {
        var server = Environment.GetEnvironmentVariable(ConnectionVariable)
            ?? throw new InvalidOperationException($"Set {ConnectionVariable} to run the API tests.");
        var database = new NpgsqlConnectionStringBuilder(server) { Database = $"slackwater_test_{Guid.NewGuid():N}" };
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.UseSetting("ConnectionStrings:SlackWater", database.ConnectionString));
        Client = _factory.CreateClient();
    }

    [TearDown]
    public async Task StopApi()
    {
        Client.Dispose();
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<SlackWaterDbContext>().Database.EnsureDeletedAsync();
        }

        await _factory.DisposeAsync();
    }

    protected async Task<TResult> QueryAsync<TResult>(Func<SlackWaterDbContext, Task<TResult>> query)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<SlackWaterDbContext>());
    }

    protected static DateTimeOffset March(int day, int hour, int minute = 0) => new(2027, 3, day, hour, minute, 0, TimeSpan.Zero);

    protected static object NewCall(
        DateTimeOffset requested, string name = "Skua", int stayMinutes = 180, double length = 80, double draught = 6.4, int priority = 1) =>
        new { vesselName = name, length, draught, needsShorePower = false, requestedArrival = requested, stayMinutes, priority };

    protected async Task<CallResponse> CreateAsync(object body)
    {
        var response = await Client.PostAsJsonAsync("/api/calls", body);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created), await response.Content.ReadAsStringAsync());
        return await ReadAsync<CallResponse>(response);
    }

    protected Task<HttpResponseMessage> PlanAsync(CallResponse call, string berth, DateTimeOffset arrival, int? revision = null) =>
        Client.PutAsJsonAsync($"/api/calls/{call.Id}/plan", new { berth, arrival, expectedRevision = revision ?? call.Revision });

    protected async Task<BoardResponse> BoardAsync(DateTimeOffset from, DateTimeOffset to) =>
        (await Client.GetFromJsonAsync<BoardResponse>($"/api/board?from={from:yyyy-MM-ddTHH:mm:ssZ}&to={to:yyyy-MM-ddTHH:mm:ssZ}", Json))!;

    protected async Task<T> GetAsync<T>(string path) => (await Client.GetFromJsonAsync<T>(path, Json))!;

    protected static async Task<T> ReadAsync<T>(HttpResponseMessage response) => (await response.Content.ReadFromJsonAsync<T>(Json))!;

    protected static StringContent Raw(string body, string type = "application/json") => new(body, Encoding.UTF8, type);

    protected static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(status), body);
            Assert.That(response.Content.Headers.ContentType?.MediaType, Is.EqualTo("application/problem+json"), body);
        });
    }
}
