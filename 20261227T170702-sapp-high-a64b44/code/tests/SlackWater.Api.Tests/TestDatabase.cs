using System.Globalization;
using Npgsql;

namespace SlackWater.Api.Tests;

/// <summary>An empty database of its own for one test, on the server that the environment names.</summary>
internal sealed class TestDatabase : IAsyncDisposable
{
    private const string ServerVariable = "ConnectionStrings__SlackWater";
    private const string MaintenanceDatabase = "postgres";

    private readonly string _name = $"slackwater_test_{Guid.NewGuid():N}";
    private readonly NpgsqlConnectionStringBuilder _server = new(
        Environment.GetEnvironmentVariable(ServerVariable)
        ?? throw new InvalidOperationException($"The tests need a PostgreSQL server in {ServerVariable}."));

    public string ConnectionString => new NpgsqlConnectionStringBuilder(_server.ConnectionString) { Database = _name, MaxPoolSize = 10 }.ConnectionString;

    public Task CreateAsync() => ExecuteAsync(MaintenanceDatabase, $"CREATE DATABASE {_name}");

    public async Task<long> CountAsync(string table) =>
        Convert.ToInt64(await ExecuteAsync(_name, $"SELECT count(*) FROM {table}"), CultureInfo.InvariantCulture);

    public async ValueTask DisposeAsync()
    {
        await using (var pool = new NpgsqlConnection(ConnectionString))
        {
            NpgsqlConnection.ClearPool(pool);
        }

        await ExecuteAsync(MaintenanceDatabase, $"DROP DATABASE IF EXISTS {_name} WITH (FORCE)");
    }

    private async Task<object?> ExecuteAsync(string database, string sql)
    {
        var target = new NpgsqlConnectionStringBuilder(_server.ConnectionString) { Database = database, Pooling = false };
        await using var connection = new NpgsqlConnection(target.ConnectionString);
        await connection.OpenAsync();
#pragma warning disable CA2100 // The only variable parts are names that the tests make up themselves.
        await using var command = new NpgsqlCommand(sql, connection);
#pragma warning restore CA2100
        return await command.ExecuteScalarAsync();
    }
}
