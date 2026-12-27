using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SlackWater.Application.Persistence;
using SlackWater.Infrastructure.Persistence;

namespace SlackWater.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString) =>
        services
            .AddDbContext<HarbourDbContext>(options => options.UseNpgsql(connectionString))
            .AddScoped<IHarbourDbContext>(provider => provider.GetRequiredService<HarbourDbContext>());

    /// <summary>Applies the migrations and seeds a database that holds no harbour yet.</summary>
    public static async Task PrepareDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HarbourDbContext>();
        await db.Database.MigrateAsync(cancellationToken);

        // Replicas may start together; the lock lets only the first one seed.
        await using var transaction = await db.BeginPlanChangeAsync(cancellationToken);
        if (!await db.Berths.AnyAsync(cancellationToken))
        {
            Seed.AddTo(db);
            await db.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }
}
