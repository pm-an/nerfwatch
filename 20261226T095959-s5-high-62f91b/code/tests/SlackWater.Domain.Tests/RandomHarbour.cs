namespace SlackWater.Domain.Tests;

/// <summary>Harbours like the ones the specification describes. The same seed gives the same harbour.</summary>
internal static class RandomHarbour
{
    private static readonly DateTimeOffset Start = new(2027, 3, 1, 0, 0, 0, TimeSpan.Zero);

    public static (HarbourState State, IReadOnlyList<DayCall> Calls) Create(int seed)
    {
        var random = new Random(seed);
        Berth[] berths = [.. Enumerable.Range(0, random.Next(3, 7)).Select(index => new Berth(
            $"B{index}", random.Next(9, 20) * 10, 5 + (random.Next(9) / 2m), index == 0 || random.Next(2) == 0))];
        var state = new HarbourState(berths, Tides(random), Rules(random), Closures(random), []);
        foreach (var visit in Enumerable.Range(0, random.Next(1, 6)).Select(_ => CreateVisit(random, berths)))
        {
            state = OneByOne.Add(state, visit);
        }

        return (state, [.. Enumerable.Range(0, random.Next(18, 41))
            .Select(_ => new DayCall(CreateVisit(random, berths), random.Next(1, 6)))]);
    }

    /// <summary>The most work the limits allow: every ship fits every berth at every state of the tide.</summary>
    public static (HarbourState State, IReadOnlyList<DayCall> Calls) CreateLargest()
    {
        var random = new Random(1);
        Berth[] berths = [.. Enumerable.Range(0, 6).Select(index => new Berth($"B{index}", 200, 9, true))];
        return (new HarbourState(berths, Tides(random), Rules(random), Closures(random), []),
            [.. Enumerable.Range(0, 40).Select(_ => new DayCall(
                CreateVisit(random, berths) with { Draught = 3 }, random.Next(1, 6)))]);
    }

    private static TidePoint[] Tides(Random random) =>
        [.. Enumerable.Range(0, 28).Select(index => new TidePoint(
            Start.AddHours(-20).AddMinutes(index * 375),
            index % 2 == 0 ? 3.9m + (random.Next(8) / 10m) : 0.5m + (random.Next(7) / 10m)))];

    private static HarbourRules[] Rules(Random random) =>
    [
        new(Start.AddDays(-60), 5, 1, 0.3m, TimeSpan.FromMinutes(30), TimeSpan.FromMinutes(60)),
        new(Start.AddHours(random.Next(10, 60)), 5.1m, 1.2m, 0.3m,
            TimeSpan.FromMinutes(random.Next(1, 5) * 15), TimeSpan.FromMinutes(random.Next(2, 6) * 15)),
    ];

    private static Closure[] Closures(Random random) =>
        [.. Enumerable.Range(0, 2).Select(_ => Start.AddMinutes(random.Next(4200)))
            .Select(from => new Closure(from, from.AddHours(random.Next(1, 7)), "Dredging"))];

    private static Visit CreateVisit(Random random, Berth[] berths)
    {
        var needsShorePower = random.Next(4) == 0;
        var longestBerth = berths.Where(berth => berth.HasShorePower || !needsShorePower).Max(berth => berth.Length);
        return new Visit(
            Guid.NewGuid(),
            random.Next(50, (int)(longestBerth / 1.1m) + 1),
            3.5m + (random.Next(42) / 10m),
            needsShorePower,
            Start.AddMinutes(random.Next(2880)),
            TimeSpan.FromMinutes(random.Next(8, 49) * 15));
    }
}
