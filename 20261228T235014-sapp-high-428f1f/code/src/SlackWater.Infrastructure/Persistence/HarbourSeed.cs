using Microsoft.EntityFrameworkCore;
using SlackWater.Domain;

namespace SlackWater.Infrastructure.Persistence;

/// <summary>The harbour an empty database starts with.</summary>
internal static class HarbourSeed
{
    private static readonly Berth[] Berths =
    [
        new("A", 120m, 6.5m, true),
        new("B", 90m, 5.0m, false),
        new("C", 180m, 9.0m, true),
    ];

    private static readonly HarbourRules Rules =
        new(At(1, 1, 0, 0), 5.0m, 1.0m, 0.3m, TimeSpan.FromMinutes(30), TimeSpan.FromMinutes(60));

    private static readonly TidePoint[] Tides =
    [
        new(At(3, 1, 0, 20), 0.6m),
        new(At(3, 1, 6, 30), 4.4m),
        new(At(3, 1, 12, 45), 0.8m),
        new(At(3, 1, 18, 55), 4.2m),
        new(At(3, 2, 1, 5), 0.7m),
        new(At(3, 2, 7, 15), 4.3m),
        new(At(3, 2, 13, 30), 0.9m),
        new(At(3, 2, 19, 40), 4.1m),
        new(At(3, 3, 1, 50), 0.8m),
        new(At(3, 3, 8, 0), 4.2m),
        new(At(3, 3, 14, 15), 1.0m),
        new(At(3, 3, 20, 25), 4.0m),
        new(At(3, 4, 2, 35), 0.9m),
    ];

    public static async Task AddToEmptyAsync(SlackWaterDbContext db, CancellationToken cancellationToken)
    {
        if (await db.Rules.AnyAsync(cancellationToken))
        {
            return;
        }

        db.AddRange(Berths);
        db.Add(Rules);
        db.AddRange(Tides);
        await db.SaveChangesAsync(cancellationToken);
    }

    private static DateTimeOffset At(int month, int day, int hour, int minute) =>
        new(2027, month, day, hour, minute, 0, TimeSpan.Zero);
}
