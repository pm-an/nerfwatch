using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SlackWater.Application.Data;

namespace SlackWater.Infrastructure;

public static class InfrastructureServices
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string? connectionString) =>
        services
            .AddDbContext<SlackWaterDbContext>(options => options.UseNpgsql(connectionString))
            .AddScoped<ISlackWaterDb>(provider => provider.GetRequiredService<SlackWaterDbContext>());

    /// <summary>Applies the migrations and adds the seed to an empty database.</summary>
    public static async Task InitializeDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SlackWaterDbContext>();
        await db.Database.MigrateAsync(cancellationToken);
        await db.RunExclusivelyAsync(() => SeedAsync(db, cancellationToken), cancellationToken);
    }

    private static async Task<int> SeedAsync(SlackWaterDbContext db, CancellationToken cancellationToken)
    {
        if (await db.Berths.AnyAsync(cancellationToken))
        {
            return 0;
        }

        db.Berths.AddRange(Seed.Berths);
        db.Rules.AddRange(Seed.Rules);
        db.Tides.AddRange(Seed.Tides);
        return await db.SaveChangesAsync(cancellationToken);
    }
}
