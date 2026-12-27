namespace SlackWater.Domain;

/// <summary>A harbour state prepared for checking the rules many times.</summary>
internal sealed class Harbour
{
    private const decimal BerthLengthPerVesselLength = 1.1m;

    private readonly TideTable _tides;
    private readonly RulesTimeline _rules;
    private readonly Period[] _closures;
    private readonly Occupation[] _planned;

    public Harbour(HarbourState state)
    {
        _tides = new TideTable(state.Tides);
        _rules = new RulesTimeline(state.Rules);
        _closures = [.. state.Closures.Select(closure => new Period(closure.From.UtcTicks, closure.To.UtcTicks))];
        _planned = [.. state.PlannedStays.Select(_rules.Occupy)];
        Berths = [.. state.Berths.OrderBy(berth => berth.Length).ThenBy(berth => berth.Code, StringComparer.Ordinal)];
    }

    /// <summary>In the order in which they are preferred: the shortest first, then by code.</summary>
    public IReadOnlyList<Berth> Berths { get; }

    public Passage PassageOf(Visit visit, long arrival)
    {
        var rules = _rules.At(arrival);
        var departure = arrival + visit.Stay.Ticks;
        var inbound = new Period(arrival - rules.Transit.Ticks, arrival);
        var moored = new Period(arrival, departure);
        var outbound = new Period(departure, departure + rules.Transit.Ticks);
        if (!_tides.Covers(inbound.Start, outbound.End))
        {
            return new Passage(rules, inbound, moored, outbound, null, null);
        }

        var inChannel = Math.Min(_tides.Lowest(inbound.Start, inbound.End), _tides.Lowest(outbound.Start, outbound.End));
        return new Passage(rules, inbound, moored, outbound, inChannel, _tides.Lowest(moored.Start, moored.End));
    }

    /// <summary>The broken rules that do not depend on the berth.</summary>
    public Violations CheckPassage(Visit visit, in Passage passage)
    {
        var broken = Violations.None;
        if (passage.LowestInChannel is not { } tide)
        {
            broken |= Violations.TideUnknown;
        }
        else if (passage.Rules.ChannelDepth + tide - passage.Rules.UnderKeelClearance < visit.Draught)
        {
            broken |= Violations.ChannelDepth;
        }

        foreach (var closure in _closures)
        {
            if (closure.Overlaps(passage.Inbound) || closure.Overlaps(passage.Outbound))
            {
                broken |= Violations.HarbourClosed;
            }
        }

        foreach (var other in _planned)
        {
            if (other.CallId != visit.CallId
                && (other.UsesChannelDuring(passage.Inbound) || other.UsesChannelDuring(passage.Outbound)))
            {
                broken |= Violations.ChannelBusy;
            }
        }

        return broken;
    }

    public Violations CheckBerth(Visit visit, in Passage passage, Berth berth)
    {
        var broken = Violations.None;
        // Divided rather than multiplied, so that no vessel length can overflow.
        if (visit.VesselLength > berth.Length / BerthLengthPerVesselLength)
        {
            broken |= Violations.BerthLength;
        }

        if (visit.NeedsShorePower && !berth.HasShorePower)
        {
            broken |= Violations.BerthPower;
        }

        if (passage.LowestAtBerth is { } tide && berth.Depth + tide - passage.Rules.BerthClearance < visit.Draught)
        {
            broken |= Violations.BerthDepth;
        }

        var turnaround = passage.Rules.Turnaround.Ticks;
        foreach (var other in _planned)
        {
            if (other.CallId != visit.CallId && other.BerthCode == berth.Code && other.IsTooCloseTo(passage.Moored, turnaround))
            {
                broken |= Violations.BerthOccupied;
            }
        }

        return broken;
    }
}
