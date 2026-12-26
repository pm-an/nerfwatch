namespace SlackWater.Domain;

/// <summary>The slots one call may take when only the fixed state counts, and the rules in force at each of them.</summary>
internal sealed class CallOptions
{
    public const int StepCount = (48 * 60 / StepMinutes) + 1;
    private const int StepMinutes = 5;
    private const int LeftOutMinutes = 4320;
    private const long StepTicks = StepMinutes * TimeSpan.TicksPerMinute;
    private static readonly VisitPlanner Rulebook = new();

    private readonly Visit visit;
    private readonly int priority;
    private readonly long requested;
    private readonly int[] rulesEnd = new int[StepCount];

    public CallOptions(HarbourState state, DayCall call)
    {
        visit = call.Visit;
        priority = call.Priority;
        requested = visit.RequestedArrival.UtcTicks;
        StayTicks = visit.Stay.Ticks;
        NextFree = [.. state.Berths.Select(berth => FreeSteps(state, berth))];
        Berths = [.. Enumerable.Range(0, NextFree.Length).Where(berth => NextFree[berth][0] < StepCount)];
        EarliestStep = Berths.Length == 0 ? StepCount : Berths.Min(berth => NextFree[berth][0]);
        ReadRules(state);
    }

    /// <summary>Per berth and step, the first step from there on that the fixed state allows, or the step count.</summary>
    public int[][] NextFree { get; }

    public long[] Transits { get; } = new long[StepCount];

    public long[] Turnarounds { get; } = new long[StepCount];

    /// <summary>Indexes of the berths with at least one free step.</summary>
    public int[] Berths { get; }

    public int EarliestStep { get; }

    public long StayTicks { get; }

    public long Cost(int step) => (long)priority * (step < StepCount ? step * StepMinutes : LeftOutMinutes);

    /// <summary>The last step that costs no more than the given amount.</summary>
    public int LastStepWithin(double cost) =>
        priority <= 0 ? StepCount - 1 : (int)Math.Clamp(cost / (priority * StepMinutes), -1, StepCount - 1);

    public long ArrivalAt(int step) => requested + (step * StepTicks);

    /// <summary>The first step at or after the moment, stopping where other rules start because they may ask for less room.</summary>
    public int StepAfter(int step, long moment) =>
        (int)Math.Min(rulesEnd[step], (moment - requested + StepTicks - 1) / StepTicks);

    public PlannedStay ToStay(string berthCode, int step) => new(visit.CallId, berthCode, MomentOf(step), visit.Stay);

    private DateTimeOffset MomentOf(int step) => visit.RequestedArrival.AddMinutes(step * StepMinutes);

    private int[] FreeSteps(HarbourState state, Berth berth)
    {
        var next = new int[StepCount + 1];
        Array.Fill(next, StepCount);
        for (var step = StepCount - 1; step >= 0; step--)
        {
            var violations = Rulebook.Check(state, visit, berth.Code, MomentOf(step));
            if (violations.Contains(ViolationCodes.BerthLength) || violations.Contains(ViolationCodes.BerthPower))
            {
                break;
            }

            next[step] = violations.Count == 0 ? step : next[step + 1];
        }

        return next;
    }

    private void ReadRules(HarbourState state)
    {
        var versions = state.Rules.OrderByDescending(version => version.ValidFrom).ToList();
        var end = StepCount;
        for (var step = StepCount - 1; step >= 0; step--)
        {
            var arrival = MomentOf(step);
            var rules = versions.First(version => version.ValidFrom <= arrival);
            Transits[step] = rules.Transit.Ticks;
            Turnarounds[step] = rules.Turnaround.Ticks;
            rulesEnd[step] = end;
            if (rules.ValidFrom > arrival.AddMinutes(-StepMinutes))
            {
                end = step;
            }
        }
    }
}
