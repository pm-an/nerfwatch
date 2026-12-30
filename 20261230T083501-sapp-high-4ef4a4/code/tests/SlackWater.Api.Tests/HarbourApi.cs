using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;
using Npgsql;
using SlackWater.Application.Calls;
using SlackWater.Application.DayPlans;

namespace SlackWater.Api.Tests;

/// <summary>The real API on a database of its own, which is dropped at the end.</summary>
internal sealed class HarbourApi : IAsyncDisposable
{
    private const string ConnectionVariable = "ConnectionStrings__SlackWater";

    private const string DocumentName = "v1";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly NpgsqlConnectionStringBuilder _connection;
    private readonly WebApplicationFactory<Program> _factory;

    private HarbourApi(NpgsqlConnectionStringBuilder connection)
    {
        _connection = connection;
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
            host.UseSetting("ConnectionStrings:SlackWater", connection.ConnectionString)
                .ConfigureTestServices(services => services.AddOpenApi(DocumentName)));
        Client = _factory.CreateClient();
    }

    public HttpClient Client { get; }

    public static async Task<HarbourApi> StartAsync()
    {
        var connection = ServerConnection();
        connection.Database = $"slackwater_test_{Guid.NewGuid():N}";
        await ExecuteOnServerAsync($"CREATE DATABASE {connection.Database}");
        return new HarbourApi(connection);
    }

    public async Task<CallResponse> CreateCallAsync(
        string requestedArrival = "2027-03-01T10:00:00Z",
        int stayMinutes = 180,
        decimal draught = 6.4m,
        decimal length = 80,
        int priority = 1,
        string vesselName = "Aurora")
    {
        var body = new { vesselName, length, draught, needsShorePower = false, requestedArrival, stayMinutes, priority };
        var response = await Client.PostAsJsonAsync("/api/calls", body);
        return await ReadAsync<CallResponse>(response, HttpStatusCode.Created);
    }

    public Task<HttpResponseMessage> PutPlanAsync(CallResponse call, string berth, string arrival) =>
        Client.PutAsJsonAsync($"/api/calls/{call.Id}/plan", new { berth, arrival, expectedRevision = call.Revision });

    public async Task<CallResponse> PlanAsync(CallResponse call, string berth, string arrival) =>
        await ReadAsync<CallResponse>(await PutPlanAsync(call, berth, arrival));

    public Task<HttpResponseMessage> PutDayPlanAsync(params DayPlanStay[] stays) =>
        Client.PutAsJsonAsync("/api/day-plan", new { stays }, Json);

    public Task<HttpResponseMessage> CancelAsync(CallResponse call) =>
        Client.PostAsJsonAsync($"/api/calls/{call.Id}/cancel", new { expectedRevision = call.Revision });

    public async Task<T> GetAsync<T>(string address) => await ReadAsync<T>(await Client.GetAsync(address));

    public static async Task<T> ReadAsync<T>(HttpResponseMessage response, HttpStatusCode expected = HttpStatusCode.OK)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.That(response.StatusCode, Is.EqualTo(expected), text);
        return JsonSerializer.Deserialize<T>(text, Json) ?? throw new AssertionException("The answer is empty.");
    }

    public static async Task<JsonElement> ReadProblemAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        var problem = await ReadAsync<JsonElement>(response, expected);
        Assert.That(response.Content.Headers.ContentType?.MediaType, Is.EqualTo("application/problem+json"));
        Assert.That(problem.GetProperty("status").GetInt32(), Is.EqualTo((int)expected));
        return problem;
    }

    public async Task<long> CountAsync(string table)
    {
        await using var connection = new NpgsqlConnection(_connection.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"SELECT count(*) FROM {table}", connection);
        return (long)(await command.ExecuteScalarAsync() ?? 0L);
    }

    /// <summary>The OpenAPI document of the API as it runs.</summary>
    public async Task<string> DescribeAsync()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var provider = scope.ServiceProvider.GetRequiredKeyedService<IOpenApiDocumentProvider>(DocumentName);
        var document = await provider.GetOpenApiDocumentAsync();
        return await document.SerializeAsJsonAsync(OpenApiSpecVersion.OpenApi3_1);
    }

    public Task DropDatabaseAsync() =>
        ExecuteOnServerAsync($"DROP DATABASE IF EXISTS {_connection.Database} WITH (FORCE)");

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await _factory.DisposeAsync();
        await DropDatabaseAsync();
    }

    private static NpgsqlConnectionStringBuilder ServerConnection() =>
        new(Environment.GetEnvironmentVariable(ConnectionVariable)
            ?? throw new InvalidOperationException($"The tests need a PostgreSQL server in {ConnectionVariable}."))
        {
            MaxPoolSize = 20,
        };

    private static async Task ExecuteOnServerAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(ServerConnection().ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}
