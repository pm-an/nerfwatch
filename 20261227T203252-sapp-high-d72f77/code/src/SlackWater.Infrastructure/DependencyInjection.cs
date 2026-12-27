using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SlackWater.Application.Abstractions;

namespace SlackWater.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString) => services
        .AddDbContext<SlackWaterDbContext>(options => options.UseNpgsql(connectionString))
        .AddScoped<ISlackWaterDb>(provider => provider.GetRequiredService<SlackWaterDbContext>());

    /// <summary>Brings the database up to date. An empty one also gets the seed, which is part of the migrations.</summary>
    public static async Task MigrateDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<SlackWaterDbContext>().Database.MigrateAsync(cancellationToken);
    }
}
