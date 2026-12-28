namespace SlackWater.Domain;

/// <summary>Questions about when a planned stay, with its transits, takes place.</summary>
public static class HarbourTimes
{
    public static bool VisitOverlaps(IReadOnlyList<HarbourRules> rules, PlannedStay stay, DateTimeOffset from, DateTimeOffset to) =>
        Of(rules, stay).Whole.Overlaps(new Interval(from.UtcTicks, to.UtcTicks));

    public static bool TransitOverlaps(IReadOnlyList<HarbourRules> rules, PlannedStay stay, Closure closure) =>
        Of(rules, stay).TransitsOverlap(new Interval(closure.From.UtcTicks, closure.To.UtcTicks));

    private static VisitTimes Of(IReadOnlyList<HarbourRules> rules, PlannedStay stay) =>
        new RuleBook(rules).Times(stay.Arrival.UtcTicks, stay.Stay);
}
