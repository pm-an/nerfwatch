namespace SlackWater.Domain;

public static class ClosureImpact
{
    /// <summary>The planned stays that lose their plan because a transit overlaps the closure.</summary>
    public static IReadOnlyList<PlannedStay> StaysHitBy(
        Closure closure,
        IReadOnlyList<HarbourRules> rules,
        IReadOnlyList<PlannedStay> plannedStays)
    {
        var ruleBook = new RuleBook(rules);
        var closed = new Period(closure.From, closure.To);
        return [.. plannedStays.Where(stay => ruleBook.PassageOf(stay).TransitOverlaps(closed))];
    }
}
