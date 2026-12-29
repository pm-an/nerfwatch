using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using SlackWater.Application.Common;
using SlackWater.Infrastructure.Persistence;

namespace SlackWater.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Keeps a busy API below the 100 connections a PostgreSQL server accepts by default.</summary>
    private const int MostConnections = 20;

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        var connection = new NpgsqlConnectionStringBuilder(connectionString) { MaxPoolSize = MostConnections };
        services.AddDbContext<HarbourDbContext>(options => options.UseNpgsql(connection.ConnectionString));
        services.AddScoped<IHarbourDb>(provider => provider.GetRequiredService<HarbourDbContext>());
        return services;
    }

    public static async Task MigrateDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<HarbourDbContext>().Database.MigrateAsync(cancellationToken);
    }
}
