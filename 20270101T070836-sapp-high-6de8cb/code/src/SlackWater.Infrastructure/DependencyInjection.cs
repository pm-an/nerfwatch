using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SlackWater.Application.Data;

namespace SlackWater.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string? connectionString) =>
        services
            .AddDbContext<HarbourDbContext>(options => options.UseNpgsql(connectionString))
            .AddScoped<IHarbourDb>(provider => provider.GetRequiredService<HarbourDbContext>());

    /// <summary>Applies the migrations and gives an empty database its harbour.</summary>
    public static async Task PrepareDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HarbourDbContext>();
        await db.Database.MigrateAsync(cancellationToken);

        // Under the planning lock, so that replicas starting together seed only once.
        await using var transaction = await db.BeginPlanningAsync(cancellationToken);
        if (await db.Berths.AnyAsync(cancellationToken))
        {
            return;
        }

        db.Berths.AddRange(Seed.Berths());
        db.Rules.AddRange(Seed.Rules());
        db.Tides.AddRange(Seed.Tides());
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
