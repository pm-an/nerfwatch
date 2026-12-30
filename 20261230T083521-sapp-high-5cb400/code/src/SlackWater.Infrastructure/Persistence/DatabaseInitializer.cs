using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace SlackWater.Infrastructure.Persistence;

public static class DatabaseInitializer
{
    /// <summary>Applies the migrations and seeds an empty database. Safe when several instances start at once.</summary>
    public static async Task InitializeDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SlackWaterDbContext>();
        await db.Database.MigrateAsync(cancellationToken);

        await using var transaction = await db.BeginHarbourTransactionAsync(cancellationToken);
        if (!await db.Berths.AnyAsync(cancellationToken))
        {
            db.Berths.AddRange(Seed.Berths);
            db.Rules.Add(Seed.Rules);
            db.Tides.AddRange(Seed.Tides);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
    }
}
