namespace SlackWater.Domain;

/// <summary>Questions about a stay that is already planned.</summary>
public static class PlannedStays
{
    /// <summary>Whether the visit, both transits included, has a moment in the period.</summary>
    public static bool VisitOverlaps(IReadOnlyList<HarbourRules> rules, PlannedStay stay, DateTimeOffset from, DateTimeOffset to)
    {
        var occupation = new RulesTimeline(rules).Occupy(stay);
        return new Period(occupation.Inbound.Start, occupation.Outbound.End).Overlaps(new Period(from.UtcTicks, to.UtcTicks));
    }

    /// <summary>Whether the ship would have to pass the channel while the harbour is closed.</summary>
    public static bool IsHitBy(IReadOnlyList<HarbourRules> rules, PlannedStay stay, Closure closure) =>
        new RulesTimeline(rules).Occupy(stay).UsesChannelDuring(new Period(closure.From.UtcTicks, closure.To.UtcTicks));
}
