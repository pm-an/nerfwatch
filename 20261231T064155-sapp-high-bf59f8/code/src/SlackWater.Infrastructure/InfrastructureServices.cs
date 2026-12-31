using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SlackWater.Application.Data;

namespace SlackWater.Infrastructure;

public static class InfrastructureServices
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, Func<IServiceProvider, string> connectionString) => services
        .AddDbContext<HarbourDbContext>((provider, options) => options.UseNpgsql(connectionString(provider)))
        .AddScoped<IHarbourDb>(provider => provider.GetRequiredService<HarbourDbContext>());

    /// <summary>Brings the database up to date; on an empty one that creates the tables and the seed.</summary>
    public static async Task MigrateDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<HarbourDbContext>().Database.MigrateAsync(cancellationToken);
    }
}
