namespace SlackWater.Domain;

/// <summary>A harbour state prepared for checking many arrivals.</summary>
internal sealed class Harbour(HarbourState state)
{
    private readonly RuleBook _rules = new(state.Rules);
    private readonly TideCurve _tides = new(state.Tides);
    private readonly Interval[] _closures = [.. state.Closures.Select(closure => new Interval(closure.From.UtcTicks, closure.To.UtcTicks))];

    public HarbourRules RulesAt(DateTimeOffset arrival) => _rules.At(arrival);

    /// <summary>The planned stays that can stand in the way of a call: all but its own.</summary>
    public IReadOnlyList<Neighbour> NeighboursOf(Guid callId) =>
        [.. state.PlannedStays
            .Where(stay => stay.CallId != callId)
            .Select(stay => new Neighbour(stay.BerthCode, Passage.Of(stay.Arrival, stay.Stay, _rules.At(stay.Arrival))))];

    public ArrivalCheck Check(Visit visit, IReadOnlyList<Neighbour> neighbours, DateTimeOffset arrival)
    {
        var rules = _rules.At(arrival);
        var passage = Passage.Of(arrival, visit.Stay, rules);
        var water = _tides.Covers(new Interval(passage.Inbound.Start, passage.Outbound.End))
            ? new Water(Math.Min(_tides.LowestIn(passage.Inbound), _tides.LowestIn(passage.Outbound)), _tides.LowestIn(passage.Stay))
            : null;
        return new ArrivalCheck(visit, rules, passage, water, neighbours, Array.Exists(_closures, passage.TransitOverlaps));
    }
}

internal sealed record Neighbour(string BerthCode, Passage Passage);

/// <summary>The lowest tide while a ship passes the channel and while it lies at its berth.</summary>
internal sealed record Water(decimal InTransit, decimal AtBerth);
