using Microsoft.EntityFrameworkCore;

namespace SlackWater.Infrastructure;

/// <summary>Brings the database up to date when the application starts.</summary>
public sealed class DatabaseSetup(SlackWaterDb db)
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        await db.Database.MigrateAsync(cancellationToken);
        await using var change = await db.BeginHarbourChangeAsync(cancellationToken);
        if (await db.Berths.AnyAsync(cancellationToken))
        {
            return;
        }

        db.Berths.AddRange(Seed.Berths);
        db.Rules.Add(Seed.Rules);
        db.TidePoints.AddRange(Seed.TidePoints);
        await db.SaveChangesAsync(cancellationToken);
        await change.CommitAsync(cancellationToken);
    }
}
