using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SlackWater.Application.Common;

namespace SlackWater.Infrastructure;

public static class DependencyInjection
{
    private const string ConnectionName = "SlackWater";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services) =>
        services
            .AddDbContext<HarbourDbContext>((provider, options) =>
                options.UseNpgsql(provider.GetRequiredService<IConfiguration>().GetConnectionString(ConnectionName)))
            .AddScoped<IHarbourStore>(provider => provider.GetRequiredService<HarbourDbContext>());

    /// <summary>Brings the database up to date. On an empty database this also adds the seed.</summary>
    public static async Task MigrateDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<HarbourDbContext>().Database.MigrateAsync(cancellationToken);
    }
}
