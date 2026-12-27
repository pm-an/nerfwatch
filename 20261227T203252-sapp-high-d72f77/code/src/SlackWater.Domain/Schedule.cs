namespace SlackWater.Domain;

internal readonly record struct Placement(int Berth, int Step)
{
    public static readonly Placement None = new(-1, Candidate.NoStep);

    public bool IsPlaced => Berth >= 0;
}

/// <summary>The added stays of a plan in the making, with what they occupy and cost.</summary>
internal sealed class Schedule
{
    private readonly Candidate[] candidates;
    private readonly Placement[] placements;
    private readonly Occupancy channel;
    private readonly Occupancy[] berths;
    private readonly long shortestTransit;
    private readonly long shortestTurnaround;

    public Schedule(Harbour harbour, Candidate[] candidates, int berthCount)
    {
        this.candidates = candidates;
        placements = new Placement[candidates.Length];
        Array.Fill(placements, Placement.None);
        channel = new Occupancy(2 * candidates.Length, 0);
        berths = new Occupancy[berthCount];
        for (var berth = 0; berth < berthCount; berth++)
        {
            berths[berth] = new Occupancy(candidates.Length, harbour.Timetable.LongestTurnaround.Ticks);
        }

        shortestTransit = harbour.Timetable.ShortestTransit.Ticks;
        shortestTurnaround = harbour.Timetable.ShortestTurnaround.Ticks;
        for (var call = 0; call < candidates.Length; call++)
        {
            Cost += CostOf(call, Placement.None);
        }
    }

    public long Cost { get; private set; }

    /// <summary>How many arrivals were probed. It measures the effort spent without reading a clock.</summary>
    public long Probes { get; private set; }

    public Placement this[int call] => placements[call];

    public void Place(int call, Placement placement)
    {
        var candidate = candidates[call];
        var arrival = candidate.Requested + (placement.Step * ArrivalGrid.StepTicks);
        var departure = arrival + candidate.Stay;
        var transit = candidate.Transit[placement.Step];
        channel.Add(arrival - transit, arrival, 0);
        channel.Add(departure, departure + transit, 0);
        berths[placement.Berth].Add(arrival, departure, candidate.Turnaround[placement.Step]);
        placements[call] = placement;
        Cost += CostOf(call, placement) - CostOf(call, Placement.None);
    }

    public void Remove(int call)
    {
        var placement = placements[call];
        var candidate = candidates[call];
        var arrival = candidate.Requested + (placement.Step * ArrivalGrid.StepTicks);
        channel.Remove(arrival - candidate.Transit[placement.Step]);
        channel.Remove(arrival + candidate.Stay);
        berths[placement.Berth].Remove(arrival);
        placements[call] = Placement.None;
        Cost += CostOf(call, Placement.None) - CostOf(call, placement);
    }

    /// <summary>The first step in the range at which the call fits this berth, or <see cref="Candidate.NoStep"/>.</summary>
    public int Earliest(int call, int berth, int from, int limit)
    {
        var candidate = candidates[call];
        var next = candidate.NextAllowed[berth];
        var step = next[from];
        while (step <= limit)
        {
            Probes++;
            var notBefore = BlockedUntil(candidate, berths[berth], step);
            if (notBefore == long.MinValue)
            {
                return step;
            }

            var later = (notBefore - candidate.Requested + ArrivalGrid.StepTicks - 1) / ArrivalGrid.StepTicks;
            step = next[(int)Math.Clamp(later, step + 1, ArrivalGrid.LastStep + 1)];
        }

        return Candidate.NoStep;
    }

    /// <summary>A moment before which the call cannot arrive, or the minimum value when this arrival is free.</summary>
    private long BlockedUntil(Candidate candidate, Occupancy berth, int step)
    {
        var arrival = candidate.Requested + (step * ArrivalGrid.StepTicks);
        var departure = arrival + candidate.Stay;
        var transit = candidate.Transit[step];
        if (berth.Clashes(arrival, departure, candidate.Turnaround[step], out var end, out var gap))
        {
            return end + Math.Max(gap, shortestTurnaround);
        }

        if (channel.Clashes(arrival - transit, arrival, 0, out end, out _))
        {
            return end + shortestTransit;
        }

        return channel.Clashes(departure, departure + transit, 0, out end, out _) ? end - candidate.Stay : long.MinValue;
    }

    private long CostOf(int call, Placement placement)
    {
        var minutes = placement.IsPlaced ? placement.Step * ArrivalGrid.StepMinutes : DayPlanCost.LeftOutMinutes;
        return candidates[call].Call.Priority * (long)minutes;
    }
}
