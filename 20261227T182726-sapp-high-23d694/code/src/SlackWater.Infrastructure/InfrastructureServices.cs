using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SlackWater.Application.Abstractions;
using SlackWater.Infrastructure.Seed;

namespace SlackWater.Infrastructure;

public static class InfrastructureServices
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string? connectionString)
    {
        services.AddDbContext<HarbourDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IHarbourDb>(provider => provider.GetRequiredService<HarbourDbContext>());
        return services;
    }

    /// <summary>Applies the migrations and fills a new database with the seed. More than one instance may do so at the same time.</summary>
    public static async Task PrepareDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HarbourDbContext>();
        await db.Database.MigrateAsync(cancellationToken);
        await using var change = await db.BeginChangeAsync(cancellationToken);
        if (await db.Berths.AnyAsync(cancellationToken))
        {
            return;
        }

        db.AddRange(HarbourSeed.Berths);
        db.AddRange(HarbourSeed.Tides);
        db.Add(HarbourSeed.Rules);
        await change.CommitAsync(cancellationToken);
    }
}
