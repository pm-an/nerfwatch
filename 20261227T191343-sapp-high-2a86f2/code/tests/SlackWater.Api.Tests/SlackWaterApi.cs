using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;

namespace SlackWater.Api.Tests;

/// <summary>The real API on an empty database of its own.</summary>
internal sealed class SlackWaterApi : WebApplicationFactory<Program>
{
    private const string ConnectionVariable = "ConnectionStrings__SlackWater";
    private const string ConnectionSetting = "ConnectionStrings:SlackWater";

    private readonly NpgsqlConnectionStringBuilder server = new(
        Environment.GetEnvironmentVariable(ConnectionVariable) ?? throw new InvalidOperationException($"{ConnectionVariable} is missing."));
    private readonly string database = $"slack_water_test_{Guid.NewGuid():N}";

    public static DateTimeOffset Now { get; } = new(2027, 2, 20, 9, 30, 0, TimeSpan.Zero);

    private string ConnectionString => new NpgsqlConnectionStringBuilder(server.ConnectionString) { Database = database }.ConnectionString;

    public static async Task<SlackWaterApi> StartAsync()
    {
        var api = new SlackWaterApi();
        await RunAsync(api.server.ConnectionString, $"CREATE DATABASE {api.database}");
        return api;
    }

    public async Task<long> CountAsync(string table)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"SELECT count(*) FROM {table}", connection);
        return (long)(await command.ExecuteScalarAsync() ?? 0L);
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await RunAsync(server.ConnectionString, $"DROP DATABASE IF EXISTS {database} WITH (FORCE)");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder) => builder
        .UseSetting(ConnectionSetting, ConnectionString)
        .ConfigureServices(services => services.Replace(ServiceDescriptor.Singleton<TimeProvider>(new FixedClock())));

    private static async Task RunAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
