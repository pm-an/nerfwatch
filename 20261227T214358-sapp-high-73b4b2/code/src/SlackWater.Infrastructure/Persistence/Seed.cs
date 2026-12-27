using System.Globalization;
using SlackWater.Application.Persistence;

namespace SlackWater.Infrastructure.Persistence;

/// <summary>The harbour that an empty database starts with.</summary>
internal static class Seed
{
    public static void AddTo(HarbourDbContext db)
    {
        db.Berths.AddRange(
            new BerthEntity { Code = "A", Length = 120m, Depth = 6.5m, HasShorePower = true },
            new BerthEntity { Code = "B", Length = 90m, Depth = 5.0m, HasShorePower = false },
            new BerthEntity { Code = "C", Length = 180m, Depth = 9.0m, HasShorePower = true });

        db.Rules.Add(new RulesEntity
        {
            ValidFrom = At("2027-01-01T00:00"),
            ChannelDepth = 5.0m,
            UnderKeelClearance = 1.0m,
            BerthClearance = 0.3m,
            TurnaroundMinutes = 30,
            TransitMinutes = 60,
        });

        db.Tides.AddRange(
            Tide("2027-03-01T00:20", 0.6m), Tide("2027-03-01T06:30", 4.4m), Tide("2027-03-01T12:45", 0.8m),
            Tide("2027-03-01T18:55", 4.2m), Tide("2027-03-02T01:05", 0.7m), Tide("2027-03-02T07:15", 4.3m),
            Tide("2027-03-02T13:30", 0.9m), Tide("2027-03-02T19:40", 4.1m), Tide("2027-03-03T01:50", 0.8m),
            Tide("2027-03-03T08:00", 4.2m), Tide("2027-03-03T14:15", 1.0m), Tide("2027-03-03T20:25", 4.0m),
            Tide("2027-03-04T02:35", 0.9m));
    }

    private static TideEntity Tide(string at, decimal height) => new() { At = At(at), Height = height };

    private static DateTimeOffset At(string utc) =>
        DateTimeOffset.Parse(utc, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);
}
