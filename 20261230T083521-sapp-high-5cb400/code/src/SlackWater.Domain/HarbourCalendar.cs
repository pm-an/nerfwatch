namespace SlackWater.Domain;

/// <summary>Rules about time that storage and planning share.</summary>
public static class HarbourCalendar
{
    /// <summary>The version valid at an arrival; the earliest one for an arrival before them all.</summary>
    public static HarbourRules RulesAt(IReadOnlyList<HarbourRules> rules, DateTimeOffset arrival) => RulesAt(rules, arrival.UtcTicks);

    /// <summary>Whether a closure overlaps the way in or the way out of a stay.</summary>
    public static bool Closes(Closure closure, DateTimeOffset arrival, TimeSpan stay, TimeSpan transit) =>
        TransitsOverlap(arrival.UtcTicks, arrival.UtcTicks + stay.Ticks, transit.Ticks, closure.From.UtcTicks, closure.To.UtcTicks);

    /// <summary>Moves a moment by a span and stops at the first and last moment a date can hold.</summary>
    public static DateTimeOffset Shift(DateTimeOffset moment, TimeSpan by) =>
        new(Math.Clamp(moment.UtcTicks + by.Ticks, DateTime.MinValue.Ticks, DateTime.MaxValue.Ticks), TimeSpan.Zero);

    internal static HarbourRules RulesAt(IReadOnlyList<HarbourRules> rules, long arrival)
    {
        HarbourRules? current = null;
        HarbourRules? earliest = null;
        foreach (var version in rules)
        {
            var from = version.ValidFrom.UtcTicks;
            if (from <= arrival && (current is null || from > current.ValidFrom.UtcTicks))
            {
                current = version;
            }

            if (earliest is null || from < earliest.ValidFrom.UtcTicks)
            {
                earliest = version;
            }
        }

        return current ?? earliest ?? throw new ArgumentException("A harbour has at least one version of the rules.", nameof(rules));
    }

    internal static bool TransitsOverlap(long arrival, long departure, long transit, long from, long to) =>
        (arrival - transit < to && from < arrival) || (departure < to && from < departure + transit);
}
