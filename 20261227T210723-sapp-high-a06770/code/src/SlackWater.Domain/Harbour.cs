namespace SlackWater.Domain;

/// <summary>The rules of a plan, against one harbour state prepared for repeated questions.</summary>
internal sealed class Harbour
{
    private const decimal LengthFactor = 1.1m;

    private readonly HarbourRules[] _rules;
    private readonly Period[] _closures;
    private readonly (PlannedStay Stay, VisitTimes Times)[] _planned;
    private readonly TideTable _tides;

    public Harbour(HarbourState state)
    {
        _rules = [.. state.Rules.OrderBy(rules => rules.ValidFrom)];
        _closures = [.. state.Closures.Select(Period.Of)];
        _tides = new TideTable(state.Tides);
        Berths = [.. state.Berths.OrderBy(berth => berth.Length).ThenBy(berth => berth.Code, StringComparer.Ordinal)];
        _planned = [.. state.PlannedStays.Select(stay => (stay, TimesOf(stay.Arrival.UtcTicks, stay.Stay)))];
    }

    /// <summary>Shortest first, then lowest code: the order in which a suggestion takes them.</summary>
    public IReadOnlyList<Berth> Berths { get; }

    public VisitTimes TimesOf(long arrival, TimeSpan stay) => VisitTimes.Of(arrival, stay, RulesAt(arrival));

    /// <summary>The broken rules that are the same for every berth.</summary>
    public void AddChannelViolations(Visit visit, VisitTimes times, ICollection<string> codes)
    {
        if (!_tides.Covers(times.Whole))
        {
            codes.Add(ViolationCodes.TideUnknown);
        }
        else if (IsTooShallow(times, visit.Draught))
        {
            codes.Add(ViolationCodes.ChannelDepth);
        }

        if (IsChannelBusy(visit.CallId, times))
        {
            codes.Add(ViolationCodes.ChannelBusy);
        }

        if (_closures.Any(times.TransitsOverlap))
        {
            codes.Add(ViolationCodes.HarbourClosed);
        }
    }

    public void AddBerthViolations(Visit visit, VisitTimes times, Berth berth, ICollection<string> codes)
    {
        // Compared with the berth first, so that an absurd vessel length cannot overflow the product.
        if (visit.VesselLength > berth.Length || visit.VesselLength * LengthFactor > berth.Length)
        {
            codes.Add(ViolationCodes.BerthLength);
        }

        if (visit.NeedsShorePower && !berth.HasShorePower)
        {
            codes.Add(ViolationCodes.BerthPower);
        }

        if (_tides.Covers(times.Whole) && berth.Depth + _tides.LowestIn(times.Berthed) - times.Rules.BerthClearance < visit.Draught)
        {
            codes.Add(ViolationCodes.BerthDepth);
        }

        if (IsBerthOccupied(visit.CallId, times, berth.Code))
        {
            codes.Add(ViolationCodes.BerthOccupied);
        }
    }

    private HarbourRules RulesAt(long arrival)
    {
        var index = _rules.Length - 1;
        while (index > 0 && _rules[index].ValidFrom.UtcTicks > arrival)
        {
            index--;
        }

        return _rules[index];
    }

    private bool IsTooShallow(VisitTimes times, decimal draught)
    {
        var lowest = Math.Min(_tides.LowestIn(times.Inbound), _tides.LowestIn(times.Outbound));
        return times.Rules.ChannelDepth + lowest - times.Rules.UnderKeelClearance < draught;
    }

    private bool IsChannelBusy(Guid callId, VisitTimes times)
    {
        foreach (var (stay, other) in _planned)
        {
            if (stay.CallId != callId && (times.TransitsOverlap(other.Inbound) || times.TransitsOverlap(other.Outbound)))
            {
                return true;
            }
        }

        return false;
    }

    private bool IsBerthOccupied(Guid callId, VisitTimes times, string berthCode)
    {
        var turnaround = times.Rules.Turnaround.Ticks;
        var blocked = new Period(times.Berthed.Start - turnaround, times.Berthed.End + turnaround);
        foreach (var (stay, other) in _planned)
        {
            if (stay.CallId != callId && stay.BerthCode == berthCode && blocked.Overlaps(other.Berthed))
            {
                return true;
            }
        }

        return false;
    }
}
