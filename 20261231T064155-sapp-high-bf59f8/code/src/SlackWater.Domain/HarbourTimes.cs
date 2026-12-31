namespace SlackWater.Domain;

/// <summary>Questions about time that code around the planners shares with them.</summary>
public static class HarbourTimes
{
    /// <summary>Moves a moment, stopping at the ends of the calendar instead of overflowing.</summary>
    public static DateTimeOffset Shift(DateTimeOffset at, TimeSpan by) => new(
        Math.Clamp(at.UtcTicks + by.Ticks, DateTimeOffset.MinValue.UtcTicks, DateTimeOffset.MaxValue.UtcTicks),
        TimeSpan.Zero);

    /// <summary>Whether the ship is between the start of its way in and the end of its way out within the period.</summary>
    public static bool VisitOverlaps(PlannedStay stay, IReadOnlyList<HarbourRules> rules, DateTimeOffset from, DateTimeOffset to) =>
        PassageOf(stay, rules).Visit.Overlaps(new(from.UtcTicks, to.UtcTicks));

    public static bool TransitOverlaps(PlannedStay stay, IReadOnlyList<HarbourRules> rules, Closure closure) =>
        PassageOf(stay, rules).TransitOverlaps(new(closure.From.UtcTicks, closure.To.UtcTicks));

    private static Passage PassageOf(PlannedStay stay, IReadOnlyList<HarbourRules> rules) =>
        new RuleBook(rules).PassageOf(stay.Arrival.UtcTicks, stay.Stay);
}
