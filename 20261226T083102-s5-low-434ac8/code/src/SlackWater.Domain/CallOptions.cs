namespace SlackWater.Domain;

/// <summary>Every arrival at which one call could be planned if no other waiting call existed. Times are ticks.</summary>
internal sealed class CallOptions
{
    private static readonly TimeSpan SearchStep = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan SearchHorizon = TimeSpan.FromHours(48);
    private static readonly string[] BerthIndependentCodes =
        [ViolationCodes.TideUnknown, ViolationCodes.ChannelDepth, ViolationCodes.ChannelBusy, ViolationCodes.HarbourClosed];

    private readonly int[] _firstFromStep;

    private CallOptions(DayCall call, int[] suitableBerths, List<Option> options)
    {
        Requested = call.Visit.RequestedArrival.UtcTicks;
        Stay = call.Visit.Stay.Ticks;
        Priority = call.Priority;
        Arrivals = [.. options.Select(option => option.Arrival.UtcTicks)];
        Berths = [.. options.Select(option => option.Berths)];
        Transits = [.. options.Select(option => option.Rules.Transit.Ticks)];
        Turnarounds = [.. options.Select(option => option.Rules.Turnaround.Ticks)];
        SuitableBerths = suitableBerths;
        SameRulesEnds = [.. options.Select(option => options.FindLastIndex(other => other.Rules == option.Rules) + 1)];
        _firstFromStep = new int[(SearchHorizon.Ticks / SearchStep.Ticks) + 1];
        var next = 0;
        for (var step = 0; step < _firstFromStep.Length; step++)
        {
            while (next < Arrivals.Length && Arrivals[next] < Requested + (step * SearchStep.Ticks))
            {
                next++;
            }

            _firstFromStep[step] = next;
        }
    }

    public long Requested { get; }

    public long Stay { get; }

    public int Priority { get; }

    public long[] Arrivals { get; }

    /// <summary>For each arrival the indexes of the berths that fit, in order of preference.</summary>
    public int[][] Berths { get; }

    public long[] Transits { get; }

    public long[] Turnarounds { get; }

    /// <summary>The berths that are long enough and have the power the vessel needs, whatever the tide.</summary>
    public int[] SuitableBerths { get; }

    /// <summary>For each arrival the index of the first later one under other harbour rules.</summary>
    public int[] SameRulesEnds { get; }

    public static CallOptions Create(IVisitPlanner planner, HarbourState state, IReadOnlyList<Berth> berths, DayCall call)
    {
        var visit = call.Visit;
        var suitable = Enumerable.Range(0, berths.Count)
            .Where(index => !planner.Check(state, visit, berths[index].Code, visit.RequestedArrival)
                .Any(code => code is ViolationCodes.BerthLength or ViolationCodes.BerthPower))
            .ToArray();
        var options = new List<Option>();
        for (var offset = TimeSpan.Zero; offset <= SearchHorizon; offset += SearchStep)
        {
            var arrival = visit.RequestedArrival + offset;
            var fitting = FittingBerths(planner, state, berths, suitable, visit, arrival);
            if (fitting.Length > 0)
            {
                options.Add(new Option(arrival, fitting, state.Rules.Where(rules => rules.ValidFrom <= arrival).MaxBy(rules => rules.ValidFrom)!));
            }
        }

        return new CallOptions(call, suitable, options);
    }

    /// <summary>The index of the first option at or after a moment, or the number of options when there is none.</summary>
    public int FirstFrom(long moment)
    {
        if (moment <= Requested)
        {
            return 0;
        }

        var step = (moment - Requested + SearchStep.Ticks - 1) / SearchStep.Ticks;
        return step < _firstFromStep.Length ? _firstFromStep[step] : Arrivals.Length;
    }

    private static int[] FittingBerths(
        IVisitPlanner planner, HarbourState state, IReadOnlyList<Berth> berths, int[] suitable, Visit visit, DateTimeOffset arrival)
    {
        var fitting = new List<int>();
        foreach (var index in suitable)
        {
            var violations = planner.Check(state, visit, berths[index].Code, arrival);
            if (violations.Count == 0)
            {
                fitting.Add(index);
            }
            else if (violations.Any(BerthIndependentCodes.Contains))
            {
                break;
            }
        }

        return [.. fitting];
    }

    private sealed record Option(DateTimeOffset Arrival, int[] Berths, HarbourRules Rules);
}
