using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace SlackWater.Api.Tests;

/// <summary>The API on a database of its own, which goes away with it.</summary>
internal sealed class SlackWaterApi : WebApplicationFactory<Program>
{
    private const string ConnectionVariable = "ConnectionStrings__SlackWater";
    private readonly string serverConnection = Environment.GetEnvironmentVariable(ConnectionVariable)
        ?? throw new InvalidOperationException($"Set {ConnectionVariable} to a PostgreSQL server.");

    private readonly string database = $"test_{Guid.NewGuid():N}";

    public SlackWaterApi() => OnServer($"CREATE DATABASE {database}");

    private string ConnectionString => new NpgsqlConnectionStringBuilder(serverConnection) { Database = database }.ConnectionString;

    public async Task<long> CountAsync(string table)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"SELECT count(*) FROM {table}", connection);
        return (long)(await command.ExecuteScalarAsync())!;
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        OnServer($"DROP DATABASE IF EXISTS {database} WITH (FORCE)");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:SlackWater", ConnectionString);
    }

    private void OnServer(string sql)
    {
        using var connection = new NpgsqlConnection(
            new NpgsqlConnectionStringBuilder(serverConnection) { Pooling = false }.ConnectionString);
        connection.Open();
        using var command = new NpgsqlCommand(sql, connection);
        command.ExecuteNonQuery();
    }
}
