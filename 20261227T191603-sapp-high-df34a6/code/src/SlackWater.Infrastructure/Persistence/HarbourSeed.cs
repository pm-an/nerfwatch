using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SlackWater.Domain;

namespace SlackWater.Infrastructure.Persistence;

/// <summary>The berths, rules and tide that an empty database starts with.</summary>
internal static class HarbourSeed
{
    private static readonly Berth[] Berths =
    [
        new("A", 120m, 6.5m, true),
        new("B", 90m, 5.0m, false),
        new("C", 180m, 9.0m, true),
    ];

    private static readonly HarbourRules Rules = new(
        Utc("2027-01-01 00:00"), 5.0m, 1.0m, 0.3m, TimeSpan.FromMinutes(30), TimeSpan.FromMinutes(60));

    private static readonly TidePoint[] Tides =
    [
        new(Utc("2027-03-01 00:20"), 0.6m),
        new(Utc("2027-03-01 06:30"), 4.4m),
        new(Utc("2027-03-01 12:45"), 0.8m),
        new(Utc("2027-03-01 18:55"), 4.2m),
        new(Utc("2027-03-02 01:05"), 0.7m),
        new(Utc("2027-03-02 07:15"), 4.3m),
        new(Utc("2027-03-02 13:30"), 0.9m),
        new(Utc("2027-03-02 19:40"), 4.1m),
        new(Utc("2027-03-03 01:50"), 0.8m),
        new(Utc("2027-03-03 08:00"), 4.2m),
        new(Utc("2027-03-03 14:15"), 1.0m),
        new(Utc("2027-03-03 20:25"), 4.0m),
        new(Utc("2027-03-04 02:35"), 0.9m),
    ];

    /// <summary>Entity Framework calls this while it holds the migration lock, so two starting servers do not both seed.</summary>
    public static async Task AddToEmptyDatabaseAsync(DbContext db, bool schemaChanged, CancellationToken cancellationToken)
    {
        if (await db.Set<Berth>().AnyAsync(cancellationToken))
        {
            return;
        }

        db.AddRange(Berths);
        db.Add(Rules);
        db.AddRange(Tides);
        await db.SaveChangesAsync(cancellationToken);
    }

    private static DateTimeOffset Utc(string text) =>
        DateTimeOffset.ParseExact(text, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);
}
