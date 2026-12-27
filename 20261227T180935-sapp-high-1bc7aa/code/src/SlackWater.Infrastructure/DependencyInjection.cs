using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SlackWater.Application.Common;

namespace SlackWater.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString) =>
        services
            .AddDbContext<SlackWaterDbContext>(options => options.UseNpgsql(connectionString))
            .AddScoped<IHarbourDb>(provider => provider.GetRequiredService<SlackWaterDbContext>());

    public static async Task MigrateDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<SlackWaterDbContext>().Database.MigrateAsync(cancellationToken);
    }
}
