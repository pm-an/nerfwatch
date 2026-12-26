namespace SlackWater.Domain;

/// <summary>
/// Every slot one call could take if no other waiting call were placed, earliest first.
/// Parallel arrays of ticks, because the search reads them millions of times.
/// </summary>
internal sealed class CallOptions
{
    private const int LeftOutMinutes = 4320;
    private const int StepMinutes = 5;
    private const int LastStep = 48 * 60 / StepMinutes;

    private CallOptions(DayCall call, IReadOnlyList<Candidate> candidates)
    {
        Visit = call.Visit;
        Requested = call.Visit.RequestedArrival.UtcTicks;
        Stay = call.Visit.Stay.Ticks;
        Priority = call.Priority;
        LeftOutCost = (long)call.Priority * LeftOutMinutes;
        Arrivals = [.. candidates.Select(candidate => Requested + (candidate.Step * StepMinutes * TimeSpan.TicksPerMinute))];
        Costs = [.. candidates.Select(candidate => (long)call.Priority * candidate.Step * StepMinutes)];
        Transits = [.. candidates.Select(candidate => candidate.Rules.Transit.Ticks)];
        Turnarounds = [.. candidates.Select(candidate => candidate.Rules.Turnaround.Ticks)];
        Berths = [.. candidates.Select(candidate => candidate.Berths)];
        BerthCount = candidates.SelectMany(candidate => candidate.Berths).Distinct().Count();
    }

    public Visit Visit { get; }

    public long Requested { get; }

    public long Stay { get; }

    public int Priority { get; }

    public long LeftOutCost { get; }

    public long[] Arrivals { get; }

    public long[] Costs { get; }

    public long[] Transits { get; }

    public long[] Turnarounds { get; }

    /// <summary>For each arrival the berths that fit, as indexes into the harbour's berths, least capable first.</summary>
    public int[][] Berths { get; }

    /// <summary>The number of different berths over all arrivals.</summary>
    public int BerthCount { get; }

    public static CallOptions For(IVisitPlanner planner, HarbourState state, DayCall call)
    {
        var suitable = Enumerable.Range(0, state.Berths.Count)
            .OrderBy(index => state.Berths[index].HasShorePower)
            .ThenBy(index => state.Berths[index].Length)
            .ThenBy(index => state.Berths[index].Depth)
            .ThenBy(index => state.Berths[index].Code, StringComparer.Ordinal)
            .ToList();
        var candidates = new List<Candidate>();
        for (var step = 0; step <= LastStep && suitable.Count > 0; step++)
        {
            var arrival = call.Visit.RequestedArrival.AddMinutes(step * StepMinutes);
            var berths = FittingBerths(planner, state, call.Visit, arrival, suitable);
            if (berths.Length > 0)
            {
                var rules = state.Rules.Where(version => version.ValidFrom <= arrival).MaxBy(version => version.ValidFrom)!;
                candidates.Add(new Candidate(step, rules, berths));
            }
        }

        return new CallOptions(call, candidates);
    }

    /// <summary>Also drops berths from <paramref name="suitable"/> that can never take the vessel.</summary>
    private static int[] FittingBerths(
        IVisitPlanner planner, HarbourState state, Visit visit, DateTimeOffset arrival, List<int> suitable)
    {
        var fitting = new List<int>();
        foreach (var berth in suitable.ToArray())
        {
            var violations = planner.Check(state, visit, state.Berths[berth].Code, arrival);
            if (violations.Count == 0)
            {
                fitting.Add(berth);
            }
            else if (violations.Any(code => code is ViolationCodes.BerthLength or ViolationCodes.BerthPower))
            {
                suitable.Remove(berth);
            }
            else if (violations.Any(code => code is not (ViolationCodes.BerthDepth or ViolationCodes.BerthOccupied)))
            {
                // The remaining rules are about the harbour, so no other berth can help at this arrival.
                break;
            }
        }

        return [.. fitting];
    }

    private sealed record Candidate(int Step, HarbourRules Rules, int[] Berths);
}
