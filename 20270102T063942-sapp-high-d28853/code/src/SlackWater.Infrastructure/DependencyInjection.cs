using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SlackWater.Application.Data;

namespace SlackWater.Infrastructure;

public static class DependencyInjection
{
    private const string ConnectionName = "SlackWater";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services) => services
        .AddDbContext<SlackWaterDbContext>((provider, options) =>
            options.UseNpgsql(provider.GetRequiredService<IConfiguration>().GetConnectionString(ConnectionName)))
        .AddScoped<ISlackWaterDb>(provider => provider.GetRequiredService<SlackWaterDbContext>());

    /// <summary>Brings the database up to date; a new one also gets the seed.</summary>
    public static async Task MigrateDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<SlackWaterDbContext>().Database.MigrateAsync(cancellationToken);
    }
}
