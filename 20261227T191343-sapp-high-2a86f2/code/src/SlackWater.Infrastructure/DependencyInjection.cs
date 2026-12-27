using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using SlackWater.Application.Data;

namespace SlackWater.Infrastructure;

public static class DependencyInjection
{
    // Several replicas share one server, so a burst of requests to one of them waits here instead of using up every connection.
    private const int MostConnections = 20;

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString) => services
        .AddDbContext<HarbourDbContext>(options => options.UseNpgsql(Limited(connectionString)))
        .AddScoped<IHarbourDb>(provider => provider.GetRequiredService<HarbourDbContext>());

    public static async Task MigrateHarbourAsync(this IServiceProvider services, CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<HarbourDbContext>().Database.MigrateAsync(cancellationToken);
    }

    private static string Limited(string connectionString) =>
        new NpgsqlConnectionStringBuilder(connectionString) { MaxPoolSize = MostConnections }.ConnectionString;
}
