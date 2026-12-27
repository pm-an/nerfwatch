namespace SlackWater.Domain;

public static class ClosureImpact
{
    /// <summary>True when the ship would pass the channel while the harbour is closed.</summary>
    public static bool Affects(Closure closure, PlannedStay stay, IReadOnlyList<HarbourRules> rules)
    {
        var watch = new HarbourWatch(new HarbourState([], [], rules, [closure], []));
        return !watch.IsOpen(watch.TimesOf(stay.Stay, stay.Arrival.UtcTicks));
    }
}
