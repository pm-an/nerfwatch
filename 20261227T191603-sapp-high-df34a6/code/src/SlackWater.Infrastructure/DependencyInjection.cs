using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SlackWater.Application.Common;
using SlackWater.Infrastructure.Persistence;

namespace SlackWater.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "SlackWater";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services) =>
        services
            .AddDbContext<HarbourDbContext>((provider, options) => options
                .UseNpgsql(provider.GetRequiredService<IConfiguration>().GetConnectionString(ConnectionStringName))
                .UseAsyncSeeding(HarbourSeed.AddToEmptyDatabaseAsync))
            .AddScoped<IHarbourDbContext>(provider => provider.GetRequiredService<HarbourDbContext>())
            .AddScoped<DatabaseHealth>();

    /// <summary>Applies the migrations and fills an empty database with the seed.</summary>
    public static async Task PrepareDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<HarbourDbContext>().Database.MigrateAsync(cancellationToken);
    }
}
