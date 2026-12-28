using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace SlackWater.Api.Tests;

/// <summary>The API on a database of its own, which disappears afterwards.</summary>
internal sealed class HarbourApi : WebApplicationFactory<Program>
{
    private const string ConnectionVariable = "ConnectionStrings__SlackWater";

    private readonly string _serverConnection;
    private readonly string _database = $"slackwater_test_{Guid.NewGuid():N}";

    private HarbourApi()
    {
        _serverConnection = Environment.GetEnvironmentVariable(ConnectionVariable)
            ?? throw new InvalidOperationException($"{ConnectionVariable} must point to a PostgreSQL server.");
        ConnectionString = new NpgsqlConnectionStringBuilder(_serverConnection) { Database = _database }.ConnectionString;
    }

    public string ConnectionString { get; }

    public static async Task<HarbourApi> StartAsync()
    {
        var api = new HarbourApi();
        await ExecuteAsync(api._serverConnection, $"CREATE DATABASE {api._database}");
        return api;
    }

    /// <summary>Brings the harbour back to its seed.</summary>
    public Task ClearAsync() =>
        ExecuteAsync(ConnectionString, "TRUNCATE calls, call_events, closures, outbox_messages");

    public async Task<long> CountAsync(string table)
    {
        await using var source = NpgsqlDataSource.Create(ConnectionString);
        await using var command = source.CreateCommand($"SELECT count(*) FROM {table}");
        return (long)(await command.ExecuteScalarAsync())!;
    }

    public async Task DropDatabaseAsync()
    {
        await DisposeAsync();
        await ExecuteAsync(_serverConnection, $"DROP DATABASE IF EXISTS {_database} WITH (FORCE)");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseSetting("ConnectionStrings:SlackWater", ConnectionString);

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var source = NpgsqlDataSource.Create(connectionString);
        await using var command = source.CreateCommand(sql);
        await command.ExecuteNonQueryAsync();
    }
}
