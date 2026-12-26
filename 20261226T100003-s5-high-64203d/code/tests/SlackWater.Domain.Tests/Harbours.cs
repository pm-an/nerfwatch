namespace SlackWater.Domain.Tests;

internal static class Harbours
{
    public static readonly DateTimeOffset Start = new(2027, 3, 1, 0, 0, 0, TimeSpan.Zero);

    public static readonly HarbourRules Rules = new(
        Start.AddDays(-60), 5.0m, 1.0m, 0.3m, TimeSpan.FromMinutes(30), TimeSpan.FromMinutes(60));

    /// <summary>One berth and water that is always deep enough, so that only berth and channel time count.</summary>
    public static HarbourState AlwaysDeep(params HarbourRules[] rules) => new(
        [new Berth("A", 200, 9.0m, true)],
        [new TidePoint(Start.AddDays(-2), 4.0m), new TidePoint(Start.AddDays(10), 4.0m)],
        rules,
        [],
        []);

    public static HarbourState Seed()
    {
        var first = Start.AddMinutes(20);
        decimal[] heights = [0.6m, 4.4m, 0.8m, 4.2m, 0.7m, 4.3m, 0.9m, 4.1m, 0.8m, 4.2m, 1.0m, 4.0m, 0.9m];
        int[] minutes = [0, 370, 745, 1115, 1485, 1855, 2230, 2600, 2970, 3340, 3715, 4085, 4455];
        return new HarbourState(
            [new Berth("A", 120, 6.5m, true), new Berth("B", 90, 5.0m, false), new Berth("C", 180, 9.0m, true)],
            [.. minutes.Zip(heights, (minute, height) => new TidePoint(first.AddMinutes(minute), height))],
            [Rules],
            [],
            []);
    }

    /// <summary>A crowded tidal harbour with fixed stays, a closure and a second version of the rules.</summary>
    public static (HarbourState State, IReadOnlyList<DayCall> Calls) Busy(int seed, int callCount, int requestGrid, int tideDays = 8)
    {
        var random = new Random(seed);
        var state = new HarbourState(
            [new Berth("A", 120, 6.5m, true), new Berth("B", 90, 5.0m, false), new Berth("C", 180, 9.0m, true), new Berth("D", 150, 7.5m, false)],
            [.. Enumerable.Range(0, tideDays * 4).Select(index => new TidePoint(
                Start.AddDays(-1).AddMinutes(index * 370), index % 2 == 0 ? 0.8m : 4.0m + (random.Next(6) / 10m)))],
            [Rules, new HarbourRules(Start.AddHours(30), 4.9m, 1.1m, 0.4m, TimeSpan.FromMinutes(45), TimeSpan.FromMinutes(40))],
            [new Closure(Start.AddHours(20), Start.AddHours(23), "Dredging")],
            []);
        foreach (var fixedCall in Enumerable.Range(0, 3).Select(_ => RandomCall(random, requestGrid)))
        {
            state = OneByOne.Add(state, fixedCall.Visit);
        }

        return (state, [.. Enumerable.Range(0, callCount).Select(_ => RandomCall(random, requestGrid))]);
    }

    public static DayCall Call(DateTimeOffset requested, int priority, int stayMinutes) =>
        new(new Visit(Guid.NewGuid(), 80, 5.0m, false, requested, TimeSpan.FromMinutes(stayMinutes)), priority);

    private static DayCall RandomCall(Random random, int requestGrid)
    {
        var id = new byte[16];
        random.NextBytes(id);
        var visit = new Visit(
            new Guid(id),
            random.Next(50, 140),
            random.Next(35, 71) / 10m,
            random.Next(4) == 0,
            Start.AddMinutes(random.Next(2880 / requestGrid) * requestGrid),
            TimeSpan.FromMinutes(random.Next(8, 49) * 15));
        return new DayCall(visit, random.Next(1, 6));
    }
}
