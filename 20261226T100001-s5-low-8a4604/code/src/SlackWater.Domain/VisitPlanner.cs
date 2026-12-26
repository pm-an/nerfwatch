namespace SlackWater.Domain;

public sealed class VisitPlanner : IVisitPlanner
{
    private const decimal LengthFactor = 1.1m;
    private const int HeightDecimals = 3;
    private static readonly TimeSpan SearchStep = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan SearchHorizon = TimeSpan.FromHours(48);

    public decimal? TideHeight(IReadOnlyList<TidePoint> tides, DateTimeOffset at)
    {
        ArgumentNullException.ThrowIfNull(tides);
        var ordered = tides.OrderBy(point => point.At).ToList();
        var next = ordered.FindIndex(point => point.At >= at);
        if (next < 0 || (next == 0 && ordered[0].At != at))
        {
            return null;
        }

        return ordered[next].At == at ? ordered[next].Height : Interpolate(ordered[next - 1], ordered[next], at);
    }

    public IReadOnlyList<string> Check(HarbourState state, Visit visit, string berthCode, DateTimeOffset arrival)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(visit);
        var berth = state.Berths.SingleOrDefault(candidate => candidate.Code == berthCode)
            ?? throw new ArgumentException($"Unknown berth '{berthCode}'.", nameof(berthCode));
        var movement = new Movement(new Period(arrival, arrival + visit.Stay), RulesAt(state, arrival));
        return [.. BerthViolations(berth, visit),
            .. DepthViolations(state.Tides, berth, visit, movement),
            .. TrafficViolations(state, visit.CallId, berthCode, movement)];
    }

    public Slot? Suggest(HarbourState state, Visit visit)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(visit);
        var berths = state.Berths.OrderBy(berth => berth.Length).ThenBy(berth => berth.Code, StringComparer.Ordinal).ToList();
        for (var offset = TimeSpan.Zero; offset <= SearchHorizon; offset += SearchStep)
        {
            var arrival = visit.RequestedArrival + offset;
            var berth = berths.Find(candidate => Check(state, visit, candidate.Code, arrival).Count == 0);
            if (berth is not null)
            {
                return new Slot(berth.Code, arrival);
            }
        }

        return null;
    }

    private static HarbourRules RulesAt(HarbourState state, DateTimeOffset at) =>
        state.Rules.Where(rules => rules.ValidFrom <= at).MaxBy(rules => rules.ValidFrom)
            ?? throw new InvalidOperationException($"No harbour rules are valid at {at:O}.");

    private static decimal Interpolate(TidePoint before, TidePoint after, DateTimeOffset at)
    {
        var progress = (at - before.At) / (after.At - before.At);
        var mean = (double)(before.Height + after.Height) / 2;
        var amplitude = (double)(before.Height - after.Height) / 2;
        return Math.Round((decimal)(mean + (amplitude * Math.Cos(Math.PI * progress))), HeightDecimals);
    }

    private static IEnumerable<string> BerthViolations(Berth berth, Visit visit)
    {
        if (berth.Length < visit.VesselLength * LengthFactor)
        {
            yield return ViolationCodes.BerthLength;
        }

        if (visit.NeedsShorePower && !berth.HasShorePower)
        {
            yield return ViolationCodes.BerthPower;
        }
    }

    private IEnumerable<string> DepthViolations(IReadOnlyList<TidePoint> tides, Berth berth, Visit visit, Movement movement)
    {
        if (LowestTide(tides, movement.Inbound) is not { } inbound
            || LowestTide(tides, movement.Outbound) is not { } outbound
            || LowestTide(tides, movement.Stay) is not { } alongside)
        {
            yield return ViolationCodes.TideUnknown;
            yield break;
        }

        if (movement.Rules.ChannelDepth + Math.Min(inbound, outbound) < visit.Draught + movement.Rules.UnderKeelClearance)
        {
            yield return ViolationCodes.ChannelDepth;
        }

        if (berth.Depth + alongside < visit.Draught + movement.Rules.BerthClearance)
        {
            yield return ViolationCodes.BerthDepth;
        }
    }

    private decimal? LowestTide(IReadOnlyList<TidePoint> tides, Period period)
    {
        if (TideHeight(tides, period.From) is not { } start || TideHeight(tides, period.To) is not { } end)
        {
            return null;
        }

        return tides.Where(point => point.At > period.From && point.At < period.To)
            .Select(point => point.Height)
            .Append(start)
            .Append(end)
            .Min();
    }

    private static IEnumerable<string> TrafficViolations(HarbourState state, Guid callId, string berthCode, Movement movement)
    {
        var others = state.PlannedStays
            .Where(stay => stay.CallId != callId)
            .Select(stay => (stay.BerthCode, Movement: new Movement(new Period(stay.Arrival, stay.Arrival + stay.Stay), RulesAt(state, stay.Arrival))))
            .ToList();
        var guarded = new Period(movement.Stay.From - movement.Rules.Turnaround, movement.Stay.To + movement.Rules.Turnaround);
        if (others.Exists(other => other.BerthCode == berthCode && other.Movement.Stay.Overlaps(guarded)))
        {
            yield return ViolationCodes.BerthOccupied;
        }

        if (others.Exists(other => movement.TransitOverlaps(other.Movement.Inbound) || movement.TransitOverlaps(other.Movement.Outbound)))
        {
            yield return ViolationCodes.ChannelBusy;
        }

        if (state.Closures.Any(closure => movement.TransitOverlaps(new Period(closure.From, closure.To))))
        {
            yield return ViolationCodes.HarbourClosed;
        }
    }

    private readonly record struct Period(DateTimeOffset From, DateTimeOffset To)
    {
        public bool Overlaps(Period other) => From < other.To && other.From < To;
    }

    private sealed record Movement(Period Stay, HarbourRules Rules)
    {
        public Period Inbound => new(Stay.From - Rules.Transit, Stay.From);

        public Period Outbound => new(Stay.To, Stay.To + Rules.Transit);

        public bool TransitOverlaps(Period period) => Inbound.Overlaps(period) || Outbound.Overlaps(period);
    }
}
