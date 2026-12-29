using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SlackWater.Application.Data;

namespace SlackWater.Infrastructure;

public static class DependencyInjection
{
    private const string ConnectionName = "SlackWater";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services) =>
        services
            .AddDbContext<HarbourDbContext>((provider, options) => options.UseNpgsql(
                provider.GetRequiredService<IConfiguration>().GetConnectionString(ConnectionName)))
            .AddScoped<IHarbourDb>(provider => provider.GetRequiredService<HarbourDbContext>());

    /// <summary>Brings the database up to date. An empty one gets the schema and the seed.</summary>
    public static async Task MigrateDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HarbourDbContext>();
        await db.Database.MigrateAsync(cancellationToken);
    }
}
