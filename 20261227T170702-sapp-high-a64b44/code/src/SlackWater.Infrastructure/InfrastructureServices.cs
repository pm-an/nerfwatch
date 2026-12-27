using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SlackWater.Application.Storage;
using SlackWater.Infrastructure.Seed;

namespace SlackWater.Infrastructure;

public static class InfrastructureServices
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString) => services
        .AddSingleton(TimeProvider.System)
        .AddDbContext<HarbourDbContext>(options => options.UseNpgsql(connectionString))
        .AddScoped<IHarbourDb>(provider => provider.GetRequiredService<HarbourDbContext>());

    /// <summary>Brings the database up to date and fills it when it is empty.</summary>
    public static async Task PrepareDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HarbourDbContext>();
        await db.Database.MigrateAsync(cancellationToken);

        // Several copies of the API may start together; only the first one may add the seed.
        await using var change = await db.BeginPlanChangeAsync(cancellationToken);
        if (await db.Berths.AnyAsync(cancellationToken))
        {
            return;
        }

        var seed = await HarbourSeed.ReadAsync(cancellationToken);
        db.AddRange(seed.Berths);
        db.AddRange(seed.Rules);
        db.AddRange(seed.Tides);
        await db.SaveChangesAsync(cancellationToken);
        await change.CommitAsync(cancellationToken);
    }
}
