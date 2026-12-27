namespace SlackWater.Domain.Tests;

/// <summary>Harbours like the ones the specification describes for judging a day plan.</summary>
internal sealed class RandomHarbour
{
    private static readonly DateTimeOffset Start = Seed.At("2027-03-01 00:00");

    private readonly Random random;

    public RandomHarbour(int seed, int calls)
    {
        random = new Random(seed);
        State = new HarbourState(CreateBerths(), CreateTides(), CreateRules(), CreateClosures(), []);
        for (var i = 0; i < 3; i++)
        {
            var visit = CreateVisit();
            if (new VisitPlanner().Suggest(State, visit) is { } slot)
            {
                State = State.With(new PlannedStay(visit.CallId, slot.BerthCode, slot.Arrival, visit.Stay));
            }
        }

        Calls = [.. Enumerable.Range(0, calls).Select(_ => new DayCall(CreateVisit(), random.Next(1, 6)))];
    }

    public HarbourState State { get; }

    public IReadOnlyList<DayCall> Calls { get; }

    private Berth[] CreateBerths() =>
        [.. "ABCDE".Select(code => new Berth(code.ToString(), random.Next(9, 20) * 10, random.Next(10, 19) / 2m, random.Next(2) == 0))];

    private TidePoint[] CreateTides() =>
        [.. Enumerable.Range(0, 34).Select(i => new TidePoint(
            Start.AddMinutes((372 * i) - 1200 + random.Next(-8, 9)),
            i % 2 == 0 ? random.Next(4, 12) / 10m : random.Next(38, 47) / 10m))];

    private HarbourRules[] CreateRules() =>
    [
        Seed.Rules,
        Seed.Rules with
        {
            ValidFrom = Start.AddHours(random.Next(20, 50)),
            ChannelDepth = 4.8m,
            Turnaround = TimeSpan.FromMinutes(45),
            Transit = TimeSpan.FromMinutes(75),
        },
    ];

    private Closure[] CreateClosures() =>
        [.. Enumerable.Range(0, 2).Select(_ => Start.AddMinutes(random.Next(4000))).Select(from => new Closure(from, from.AddHours(3), "Fog"))];

    private Visit CreateVisit() => new(
        new Guid(random.Next(), 0, 0, new byte[8]),
        random.Next(50, 140),
        random.Next(35, 72) / 10m,
        random.Next(4) == 0,
        Start.AddMinutes(random.Next(2880)),
        TimeSpan.FromMinutes(random.Next(120, 721)));
}
