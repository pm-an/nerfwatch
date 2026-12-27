using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using SlackWater.Infrastructure;

namespace SlackWater.Api.Tests;

/// <summary>The whole API on a database of its own, which goes away with it.</summary>
internal sealed class TestHarbour : WebApplicationFactory<Program>
{
    private const string ConnectionVariable = "ConnectionStrings__SlackWater";

    private readonly string _connectionString = new NpgsqlConnectionStringBuilder(
        Environment.GetEnvironmentVariable(ConnectionVariable)
            ?? throw new InvalidOperationException($"Set {ConnectionVariable} to run these tests."))
    {
        Database = $"slackwater_test_{Guid.NewGuid():N}",
        Pooling = true,
        MaxPoolSize = 10,
    }.ConnectionString;

    public static DateTimeOffset Now { get; } = new(2027, 2, 27, 9, 30, 0, TimeSpan.Zero);

    public async Task<T> QueryAsync<T>(Func<HarbourDbContext, Task<T>> query)
    {
        await using var scope = Services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<HarbourDbContext>());
    }

    public Task ClearCallsAndClosuresAsync() =>
        QueryAsync(db => db.Database.ExecuteSqlAsync($"TRUNCATE calls, call_events, outbox_messages, closures"));

    public override async ValueTask DisposeAsync()
    {
        await QueryAsync(db => db.Database.EnsureDeletedAsync());
        await base.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:SlackWater", _connectionString);
        builder.UseSetting("Logging:LogLevel:Default", "Critical");
        builder.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(new StoppedClock()));
    }

    private sealed class StoppedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
