using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SlackWater.Application.Abstractions;

namespace SlackWater.Infrastructure;

public static class DependencyInjection
{
    private const string ConnectionStringName = "SlackWater";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services) => services
        .AddDbContext<HarbourDbContext>((provider, options) => options
            .UseNpgsql(provider.GetRequiredService<IConfiguration>().GetConnectionString(ConnectionStringName))
            .UseAsyncSeeding((db, _, cancellationToken) => HarbourSeed.AddAsync(db, cancellationToken)))
        .AddScoped<IHarbourDbContext>(provider => provider.GetRequiredService<HarbourDbContext>());

    /// <summary>Brings the database up to date and seeds it when it is empty.</summary>
    public static async Task MigrateDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<HarbourDbContext>().Database.MigrateAsync(cancellationToken);
    }
}
