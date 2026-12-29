using Npgsql;

namespace SlackWater.Api.Tests;

/// <summary>Gives every test its own database, copied from one that the API migrated and seeded itself.</summary>
[SetUpFixture]
public sealed class TestDatabases
{
    private const string Prefix = "slackwater_test_";

    private static readonly string _server = Environment.GetEnvironmentVariable("ConnectionStrings__SlackWater")
        ?? throw new InvalidOperationException("ConnectionStrings__SlackWater has to name a PostgreSQL server for the tests.");

    private static readonly string _template = Prefix + Guid.NewGuid().ToString("N");

    [OneTimeSetUp]
    public static async Task CreateTemplateAsync()
    {
        await RunAsync($"CREATE DATABASE {_template}");
        await using var api = new HarbourApi(_template);
        await api.StartAsync();
    }

    [OneTimeTearDown]
    public static Task DropTemplateAsync() => DropAsync(_template);

    public static async Task<string> CreateAsync()
    {
        var name = Prefix + Guid.NewGuid().ToString("N");
        await RunAsync($"CREATE DATABASE {name} TEMPLATE {_template}");
        return name;
    }

    public static Task DropAsync(string name) => RunAsync($"DROP DATABASE {name} WITH (FORCE)");

    public static string ConnectionTo(string name) =>
        new NpgsqlConnectionStringBuilder(_server) { Database = name, Pooling = false }.ConnectionString;

    private static async Task RunAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(ConnectionTo("postgres"));
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}
