namespace SlackWater.Domain;

/// <summary>A harbour state prepared for checking many plans.</summary>
internal sealed class Harbour
{
    private const decimal LengthFactor = 1.1m;

    private readonly TideTable tides;
    private readonly HarbourRules[] rules;
    private readonly Closure[] closures;
    private readonly FixedStay[] stays;

    public Harbour(HarbourState state)
    {
        tides = new TideTable(state.Tides);
        rules = [.. state.Rules.OrderBy(rule => rule.ValidFrom)];
        closures = [.. state.Closures];
        Berths = [.. state.Berths.OrderBy(berth => berth.Length).ThenBy(berth => berth.Code, StringComparer.Ordinal)];
        stays = [.. state.PlannedStays.Select(Fix)];
    }

    /// <summary>Shortest first, then by code: the order of preference for a suggestion.</summary>
    public IReadOnlyList<Berth> Berths { get; }

    public HarbourRules RulesAt(long arrival)
    {
        var index = rules.Length - 1;
        while (index > 0 && rules[index].ValidFrom.UtcTicks > arrival)
        {
            index--;
        }

        return rules[index];
    }

    public IEnumerable<HarbourRules> RulesBetween(long from, long to) =>
        rules.Where(rule => rule.ValidFrom.UtcTicks > from && rule.ValidFrom.UtcTicks <= to).Prepend(RulesAt(from));

    public List<string> Violations(Visit visit, Berth berth, long arrival)
    {
        var rule = RulesAt(arrival);
        var times = new StayTimes(arrival, arrival + visit.Stay.Ticks, rule.Transit.Ticks);
        var tideKnown = tides.Covers(times.Start, times.End);
        var broken = new List<string>();

        AddIf(broken, !tideKnown, ViolationCodes.TideUnknown);
        // The first comparison keeps absurdly long vessels from overflowing the multiplication.
        AddIf(broken, visit.VesselLength > berth.Length || visit.VesselLength * LengthFactor > berth.Length, ViolationCodes.BerthLength);
        AddIf(broken, visit.NeedsShorePower && !berth.HasShorePower, ViolationCodes.BerthPower);
        if (tideKnown)
        {
            AddDepthViolations(broken, visit, berth, rule, times);
        }

        AddTrafficViolations(broken, visit.CallId, berth.Code, times, rule.Turnaround.Ticks);
        AddIf(broken, Array.Exists(closures, c => times.TransitOverlaps(c.From.UtcTicks, c.To.UtcTicks)), ViolationCodes.HarbourClosed);
        return broken;
    }

    private void AddDepthViolations(List<string> broken, Visit visit, Berth berth, HarbourRules rule, StayTimes times)
    {
        // The draught stays alone on one side so that an absurd value cannot overflow.
        var channelWater = Math.Min(tides.Lowest(times.Start, times.Arrival), tides.Lowest(times.Departure, times.End));
        AddIf(broken, visit.Draught > rule.ChannelDepth + channelWater - rule.UnderKeelClearance, ViolationCodes.ChannelDepth);

        var berthWater = tides.Lowest(times.Arrival, times.Departure);
        AddIf(broken, visit.Draught > berth.Depth + berthWater - rule.BerthClearance, ViolationCodes.BerthDepth);
    }

    private void AddTrafficViolations(List<string> broken, Guid callId, string berthCode, StayTimes times, long turnaround)
    {
        var occupied = false;
        var busy = false;
        foreach (var other in stays)
        {
            if (other.CallId != callId)
            {
                occupied |= other.BerthCode == berthCode && times.CrowdsBerth(other.Times, turnaround);
                busy |= times.TransitOverlaps(other.Times);
            }
        }

        AddIf(broken, occupied, ViolationCodes.BerthOccupied);
        AddIf(broken, busy, ViolationCodes.ChannelBusy);
    }

    private FixedStay Fix(PlannedStay stay)
    {
        var arrival = stay.Arrival.UtcTicks;
        var times = new StayTimes(arrival, arrival + stay.Stay.Ticks, RulesAt(arrival).Transit.Ticks);
        return new FixedStay(stay.CallId, stay.BerthCode, times);
    }

    private static void AddIf(List<string> broken, bool isBroken, string code)
    {
        if (isBroken)
        {
            broken.Add(code);
        }
    }

    private readonly record struct FixedStay(Guid CallId, string BerthCode, StayTimes Times);
}
