namespace SlackWater.Domain.Planning;

/// <summary>What holds for one arrival whatever the berth.</summary>
internal readonly record struct ArrivalCheck(long Arrival, HarbourRules Rules, Violations Violations, decimal? LowestStayTide);

/// <summary>A harbour state prepared for checking many arrivals.</summary>
internal sealed class Harbour
{
    private readonly TideCurve _tides;
    private readonly HarbourRules[] _rules;
    private readonly (long From, long To)[] _closures;
    private readonly PlacedStay[] _stays;

    public Harbour(HarbourState state)
    {
        _tides = new TideCurve(state.Tides);
        _rules = [.. state.Rules.OrderBy(rules => rules.ValidFrom)];
        _closures = [.. state.Closures.Select(closure => (closure.From.UtcTicks, closure.To.UtcTicks))];
        _stays = [.. state.PlannedStays.Select(Place)];
        Berths = [.. state.Berths.OrderBy(berth => berth.Length).ThenBy(berth => berth.Code, StringComparer.Ordinal)];
    }

    /// <summary>Shortest first, then by code: the order in which a suggestion prefers them.</summary>
    public IReadOnlyList<Berth> Berths { get; }

    public IReadOnlyList<HarbourRules> Rules => _rules;

    public ArrivalCheck At(Visit visit, long arrival)
    {
        var rules = HarbourCalendar.RulesAt(_rules, arrival);
        var transit = rules.Transit.Ticks;
        var departure = arrival + visit.Stay.Ticks;
        var violations = Violations.None;
        decimal? lowestStayTide = null;

        if (!_tides.Covers(arrival - transit, departure + transit))
        {
            violations |= Violations.TideUnknown;
        }
        else
        {
            var lowest = Math.Min(_tides.LowestBetween(arrival - transit, arrival), _tides.LowestBetween(departure, departure + transit));
            // Subtracting from the draught cannot overflow, however large the draught is.
            if (lowest < visit.Draught - rules.ChannelDepth + rules.UnderKeelClearance)
            {
                violations |= Violations.ChannelDepth;
            }

            lowestStayTide = _tides.LowestBetween(arrival, departure);
        }

        violations |= ChannelViolations(visit, arrival, transit);
        return new ArrivalCheck(arrival, rules, violations, lowestStayTide);
    }

    public Violations AtBerth(in ArrivalCheck check, Visit visit, Berth berth)
    {
        var violations = Violations.None;

        // The first comparison keeps the multiplication from overflowing.
        if (visit.VesselLength > berth.Length || visit.VesselLength * 1.1m > berth.Length)
        {
            violations |= Violations.BerthLength;
        }

        if (visit.NeedsShorePower && !berth.HasShorePower)
        {
            violations |= Violations.BerthPower;
        }

        if (check.LowestStayTide is { } tide && tide < visit.Draught - berth.Depth + check.Rules.BerthClearance)
        {
            violations |= Violations.BerthDepth;
        }

        foreach (var other in _stays)
        {
            if (other.CallId != visit.CallId && other.BerthCode == berth.Code
                && Clashes.Berth(visit.Stay.Ticks, check.Rules.Turnaround.Ticks, other).Contains(check.Arrival))
            {
                violations |= Violations.BerthOccupied;
            }
        }

        return violations;
    }

    private Violations ChannelViolations(Visit visit, long arrival, long transit)
    {
        var violations = Violations.None;
        Span<OpenRange> ranges = stackalloc OpenRange[Clashes.ChannelRanges];
        foreach (var other in _stays)
        {
            if (other.CallId == visit.CallId)
            {
                continue;
            }

            Clashes.Channel(visit.Stay.Ticks, transit, other, ranges);
            foreach (var range in ranges)
            {
                if (range.Contains(arrival))
                {
                    violations |= Violations.ChannelBusy;
                }
            }
        }

        foreach (var closure in _closures)
        {
            if (HarbourCalendar.TransitsOverlap(arrival, arrival + visit.Stay.Ticks, transit, closure.From, closure.To))
            {
                violations |= Violations.HarbourClosed;
            }
        }

        return violations;
    }

    private PlacedStay Place(PlannedStay stay)
    {
        var arrival = stay.Arrival.UtcTicks;
        var transit = HarbourCalendar.RulesAt(_rules, arrival).Transit.Ticks;
        return new PlacedStay(stay.CallId, stay.BerthCode, arrival, arrival + stay.Stay.Ticks, transit);
    }
}
