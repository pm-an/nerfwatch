using Microsoft.EntityFrameworkCore;

namespace SlackWater.Infrastructure;

/// <summary>Brings the database up to date and seeds it when it is empty.</summary>
public sealed class DatabaseStartup(SlackWaterDbContext db)
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        await db.Database.MigrateAsync(cancellationToken);

        await using var write = await db.BeginWriteAsync(cancellationToken);
        if (await db.Berths.AnyAsync(cancellationToken))
        {
            return;
        }

        db.Berths.AddRange(HarbourSeed.Berths());
        db.Rules.Add(HarbourSeed.Rules());
        db.Tides.AddRange(HarbourSeed.Tides());
        await db.SaveChangesAsync(cancellationToken);
        await write.CommitAsync(cancellationToken);
    }
}
