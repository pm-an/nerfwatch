using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SlackWater.Application.Storage;

namespace SlackWater.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string? connectionString) =>
        services
            .AddDbContext<HarbourDbContext>(options => options.UseNpgsql(connectionString))
            .AddScoped<IHarbourDb>(provider => provider.GetRequiredService<HarbourDbContext>());

    /// <summary>Brings the database up to date and fills it when it is empty.</summary>
    public static async Task PrepareDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HarbourDbContext>();
        await db.Database.MigrateAsync(cancellationToken);
        await db.ChangePlansAsync<int>(token => SeedAsync(db, token), cancellationToken);
    }

    private static async Task<Application.Common.Result<int>> SeedAsync(HarbourDbContext db, CancellationToken cancellationToken)
    {
        if (await db.Berths.AnyAsync(cancellationToken))
        {
            return 0;
        }

        db.AddRange(HarbourSeed.Berths);
        db.AddRange(HarbourSeed.Tides);
        db.Add(HarbourSeed.Rules);
        return await db.SaveChangesAsync(cancellationToken);
    }
}
