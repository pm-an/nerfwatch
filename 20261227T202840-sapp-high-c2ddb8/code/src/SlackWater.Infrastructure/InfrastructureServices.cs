using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SlackWater.Application.Storage;

namespace SlackWater.Infrastructure;

public static class InfrastructureServices
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString) =>
        services
            .AddDbContext<SlackWaterDbContext>(options => options.UseNpgsql(connectionString))
            .AddScoped<ISlackWaterDb>(provider => provider.GetRequiredService<SlackWaterDbContext>());

    /// <summary>Brings the database to the current version. A new one also gets the seed.</summary>
    public static async Task MigrateDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<SlackWaterDbContext>().Database.MigrateAsync(cancellationToken);
    }
}
