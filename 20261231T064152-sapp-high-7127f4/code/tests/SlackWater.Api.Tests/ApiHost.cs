using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace SlackWater.Api.Tests;

/// <summary>The API on a database of its own, on the server of the configured connection string.</summary>
internal sealed class ApiHost : WebApplicationFactory<Program>
{
    private const string ConnectionVariable = "ConnectionStrings__SlackWater";

    private readonly NpgsqlConnectionStringBuilder server = new(
        Environment.GetEnvironmentVariable(ConnectionVariable) ?? throw new InvalidOperationException($"Set {ConnectionVariable} to run these tests."));

    private readonly string database = $"slackwater_test_{Guid.NewGuid():N}";

    private ApiHost()
    {
    }

    public MovingClock Clock { get; } = new();

    private string ConnectionString => new NpgsqlConnectionStringBuilder(server.ConnectionString) { Database = database }.ConnectionString;

    public static async Task<ApiHost> StartAsync()
    {
        var host = new ApiHost();
        await host.OnServerAsync($"CREATE DATABASE {host.database}");
        _ = host.Server;
        return host;
    }

    public async Task<T> QueryAsync<T>(string sql)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        return (T)(await command.ExecuteScalarAsync())!;
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await using (var connection = new NpgsqlConnection(ConnectionString))
        {
            NpgsqlConnection.ClearPool(connection);
        }

        await OnServerAsync($"DROP DATABASE {database} WITH (FORCE)");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder
            .UseSetting("ConnectionStrings:SlackWater", ConnectionString)
            .UseSetting("Logging:LogLevel:Default", "None")
            .ConfigureTestServices(services => services.AddSingleton<TimeProvider>(Clock));

    private async Task OnServerAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(server.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}
