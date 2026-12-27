namespace SlackWater.Domain.DayPlanning;

internal sealed record Placement(int Berth, int Step, Period Moored, long Transit, long Turnaround)
{
    public Period Inbound => new(Moored.Start - Transit, Moored.Start);

    public Period Outbound => new(Moored.End, Moored.End + Transit);

    /// <summary>Whether the two cannot both be in a schedule.</summary>
    public bool Excludes(Placement other)
    {
        // Both placements have to keep the turnaround of their own rules.
        var gap = Math.Max(Turnaround, other.Turnaround);
        var berthTaken = Berth == other.Berth
            && Moored.Start < other.Moored.End + gap && other.Moored.Start < Moored.End + gap;
        return berthTaken
            || Inbound.Overlaps(other.Inbound) || Inbound.Overlaps(other.Outbound)
            || Outbound.Overlaps(other.Inbound) || Outbound.Overlaps(other.Outbound);
    }
}

/// <summary>Calls placed among each other. Every placement in it keeps the rules.</summary>
internal sealed class Schedule
{
    private const int WorkPerRules = 8;
    private const int CallsPerWorkUnit = 16;

    private readonly IReadOnlyList<CallOptions> _calls;
    private readonly Placement?[] _placements;
    private readonly StepSet _channel = new();
    private readonly StepSet[] _berths;

    public Schedule(IReadOnlyList<CallOptions> calls, int berthCount)
    {
        _calls = calls;
        _placements = new Placement?[calls.Count];
        _berths = [.. Enumerable.Range(0, berthCount).Select(_ => new StepSet())];
        Cost = calls.Sum(call => call.LeftOutCost);
    }

    public long Cost { get; private set; }

    public int PlacedCount { get; private set; }

    /// <summary>A measure of the effort spent so far that does not depend on the machine.</summary>
    public long Work { get; private set; }

    public Placement? this[int call] => _placements[call];

    public Placement?[] Snapshot() => [.. _placements];

    public void Restore(Placement?[] snapshot)
    {
        snapshot.CopyTo(_placements, 0);
        PlacedCount = 0;
        Cost = 0;
        for (var call = 0; call < _placements.Length; call++)
        {
            var placement = _placements[call];
            PlacedCount += placement is null ? 0 : 1;
            Cost += placement is null ? _calls[call].LeftOutCost : _calls[call].CostAt(placement.Step);
        }
    }

    public void Remove(int call)
    {
        if (_placements[call] is { } placement)
        {
            Cost += _calls[call].LeftOutCost - _calls[call].CostAt(placement.Step);
            PlacedCount--;
            _placements[call] = null;
        }
    }

    /// <summary>
    /// Places a call that is not placed at its earliest free step. With a chance of
    /// <paramref name="blink"/> a berth is overlooked, which lets the search try other layouts.
    /// </summary>
    public void TryInsert(int call, Random random, double blink)
    {
        var options = _calls[call];
        Placement? chosen = null;
        var ties = 0;
        foreach (var rules in options.Options)
        {
            BlockTaken(options.Call.Visit, rules);
            foreach (var option in rules.Berths)
            {
                var step = option.Open.FirstOutside(_channel, _berths[option.Berth]);
                if (step < 0 || (chosen is not null && step > chosen.Step) || (blink > 0 && random.NextDouble() < blink))
                {
                    continue;
                }

                ties = chosen is null || step < chosen.Step ? 1 : ties + 1;
                if (random.Next(ties) == 0)
                {
                    chosen = PlacementAt(options.Call.Visit, rules, option.Berth, step);
                }
            }
        }

        if (chosen is not null)
        {
            _placements[call] = chosen;
            PlacedCount++;
            Cost += options.CostAt(chosen.Step) - options.LeftOutCost;
        }
    }

    /// <summary>
    /// Moves or adds a call to a step chosen at random, early ones more often, and takes out
    /// whatever stands in the way.
    /// </summary>
    public void Force(int call, Random random)
    {
        Remove(call);
        var options = _calls[call];
        var rules = options.Options[random.Next(options.Options.Count)];
        var option = rules.Berths[random.Next(rules.Berths.Count)];
        var from = (int)(ArrivalSteps.Count * Math.Pow(random.NextDouble(), 2));
        var step = option.Open.FirstFrom(from);
        if (step < 0)
        {
            step = option.Open.FirstFrom(0);
        }

        var placement = PlacementAt(options.Call.Visit, rules, option.Berth, step);
        for (var other = 0; other < _placements.Length; other++)
        {
            if (_placements[other] is { } taken && taken.Excludes(placement))
            {
                Remove(other);
            }
        }

        _placements[call] = placement;
        PlacedCount++;
        Cost += options.CostAt(step) - options.LeftOutCost;
    }

    private static Placement PlacementAt(Visit visit, RulesOptions rules, int berth, int step)
    {
        var arrival = ArrivalSteps.ArrivalAt(visit, step);
        return new Placement(berth, step, new Period(arrival, arrival + visit.Stay.Ticks), rules.Transit, rules.Turnaround);
    }

    private void BlockTaken(Visit visit, RulesOptions rules)
    {
        _channel.Clear();
        foreach (var berth in _berths)
        {
            berth.Clear();
        }

        // Passing over the calls that are not placed costs a little too, which matters when there are thousands.
        Work += PlacedCount + (_placements.Length / CallsPerWorkUnit) + WorkPerRules;
        var requested = visit.RequestedArrival.UtcTicks;
        var stay = visit.Stay.Ticks;
        foreach (var other in _placements)
        {
            if (other is null)
            {
                continue;
            }

            // Both placements have to keep the turnaround of their own rules.
            var gap = Math.Max(rules.Turnaround, other.Turnaround);
            Block(_berths[other.Berth], requested, other.Moored.Start - gap - stay, other.Moored.End + gap);
            if (rules.Transit > 0 && other.Transit > 0)
            {
                BlockChannel(requested, stay, rules.Transit, other.Inbound);
                BlockChannel(requested, stay, rules.Transit, other.Outbound);
            }
        }
    }

    private void BlockChannel(long requested, long stay, long transit, Period taken)
    {
        Block(_channel, requested, taken.Start, taken.End + transit);
        Block(_channel, requested, taken.Start - stay - transit, taken.End - stay);
    }

    /// <summary>Blocks the steps whose arrival lies between the two moments, both excluded.</summary>
    private static void Block(StepSet set, long requested, long after, long before)
    {
        if (before > requested && after < requested + ((ArrivalSteps.Count - 1) * ArrivalSteps.Ticks))
        {
            set.Block(StepOf(after - requested) + 1, StepOf(before - requested - 1));
        }
    }

    private static long StepOf(long ticks) =>
        ticks >= 0 ? ticks / ArrivalSteps.Ticks : -((-ticks + ArrivalSteps.Ticks - 1) / ArrivalSteps.Ticks);
}
