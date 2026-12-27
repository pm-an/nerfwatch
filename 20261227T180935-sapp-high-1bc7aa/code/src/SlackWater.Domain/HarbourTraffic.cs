namespace SlackWater.Domain;

/// <summary>Answers questions about stays that are already planned.</summary>
public static class HarbourTraffic
{
    /// <summary>Whether the visit, both transits included, overlaps the period.</summary>
    public static bool IsInPeriod(IReadOnlyList<HarbourRules> rules, PlannedStay stay, DateTimeOffset from, DateTimeOffset to)
    {
        var passage = PassageOf(rules, stay);
        return new Interval(passage.Inbound.Start, passage.Outbound.End).Overlaps(new Interval(from.UtcTicks, to.UtcTicks));
    }

    /// <summary>Whether one of the transits overlaps the closure.</summary>
    public static bool IsBlockedBy(IReadOnlyList<HarbourRules> rules, PlannedStay stay, Closure closure) =>
        PassageOf(rules, stay).TransitOverlaps(new Interval(closure.From.UtcTicks, closure.To.UtcTicks));

    /// <summary>Codes of every rule broken by the new stays, checked with all of them in place, each at most once.</summary>
    public static IReadOnlyList<string> Check(
        IVisitPlanner planner, HarbourState state, IReadOnlyList<Visit> visits, IReadOnlyList<PlannedStay> newStays)
    {
        var moved = newStays.Select(stay => stay.CallId).ToHashSet();
        var planned = state with { PlannedStays = [.. state.PlannedStays.Where(stay => !moved.Contains(stay.CallId)), .. newStays] };
        return [.. newStays
            .Join(visits, stay => stay.CallId, visit => visit.CallId, (stay, visit) => planner.Check(planned, visit, stay.BerthCode, stay.Arrival))
            .SelectMany(codes => codes)
            .Distinct()];
    }

    private static Passage PassageOf(IReadOnlyList<HarbourRules> rules, PlannedStay stay) =>
        Passage.Of(stay.Arrival, stay.Stay, new RuleBook(rules).At(stay.Arrival));
}
