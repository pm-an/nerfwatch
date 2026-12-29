namespace SlackWater.Domain;

/// <summary>When a planned stay takes the water, under the rules in force at its arrival.</summary>
public static class StayTiming
{
    public static bool TransitOverlaps(IReadOnlyList<HarbourRules> rules, PlannedStay stay, Closure closure) =>
        MovementOf(rules, stay).TransitOverlaps(Window.Of(closure.From, closure.To));

    public static bool VisitOverlaps(IReadOnlyList<HarbourRules> rules, PlannedStay stay, DateTimeOffset from, DateTimeOffset to) =>
        MovementOf(rules, stay).Whole.Overlaps(Window.Of(from, to));

    private static Movement MovementOf(IReadOnlyList<HarbourRules> rules, PlannedStay stay) =>
        Movement.Of(stay.Arrival.UtcTicks, stay.Stay, new RuleBook(rules).At(stay.Arrival.UtcTicks).Transit);
}
