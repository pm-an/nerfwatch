using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace SlackWater.Api.Tests;

/// <summary>The real API on a database of its own, on the server that the connection string of the environment names.</summary>
internal sealed class TestServer : WebApplicationFactory<Program>
{
    private const string ConnectionVariable = "ConnectionStrings__SlackWater";
    private const string ConnectionSetting = "ConnectionStrings:SlackWater";

    private readonly string database = $"slackwater_test_{Guid.NewGuid():N}";

    public static async Task<TestServer> StartAsync()
    {
        var server = new TestServer();
        await RunOnServerAsync($"CREATE DATABASE {server.database}");
        return server;
    }

    public async Task RunSqlAsync(string sql)
    {
        await using var connection = await OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    public async Task<long> CountAsync(string table)
    {
        await using var connection = await OpenAsync();
        await using var command = new NpgsqlCommand($"SELECT count(*) FROM {table}", connection);
        return (long)(await command.ExecuteScalarAsync())!;
    }

    public async Task DeleteDatabaseAsync() => await RunOnServerAsync($"DROP DATABASE IF EXISTS {database} WITH (FORCE)");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting(ConnectionSetting, ConnectionTo(database));
        builder.UseSetting("Logging:LogLevel:Default", "Critical");
    }

    private static string ConnectionTo(string database)
    {
        var server = Environment.GetEnvironmentVariable(ConnectionVariable)
            ?? throw new InvalidOperationException($"Set {ConnectionVariable} to a PostgreSQL server that may create databases.");
        return new NpgsqlConnectionStringBuilder(server) { Database = database, Pooling = database != "postgres" }.ConnectionString;
    }

    private static async Task RunOnServerAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(ConnectionTo("postgres"));
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    private async Task<NpgsqlConnection> OpenAsync()
    {
        var connection = new NpgsqlConnection(ConnectionTo(database));
        await connection.OpenAsync();
        return connection;
    }
}
