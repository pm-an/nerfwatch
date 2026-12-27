namespace SlackWater.Domain;

/// <summary>Which rules are in force for an arrival, and when a stay then uses the harbour.</summary>
public sealed class Timetable
{
    private readonly HarbourRules[] versions;

    public Timetable(IReadOnlyList<HarbourRules> rules)
    {
        versions = [.. rules.OrderBy(version => version.ValidFrom)];
        LongestTransit = versions.Max(version => version.Transit);
        ShortestTransit = versions.Min(version => version.Transit);
        LongestTurnaround = versions.Max(version => version.Turnaround);
        ShortestTurnaround = versions.Min(version => version.Turnaround);
    }

    public TimeSpan LongestTransit { get; }

    public TimeSpan ShortestTransit { get; }

    public TimeSpan LongestTurnaround { get; }

    public TimeSpan ShortestTurnaround { get; }

    /// <summary>The last version that started by the arrival, or the first one when none had.</summary>
    public HarbourRules At(DateTimeOffset arrival)
    {
        var current = versions[0];
        foreach (var version in versions)
        {
            if (version.ValidFrom <= arrival)
            {
                current = version;
            }
        }

        return current;
    }

    public bool TransitsOverlap(DateTimeOffset arrival, TimeSpan stay, DateTimeOffset from, DateTimeOffset to) =>
        Transits.Of(arrival.UtcTicks, stay.Ticks, At(arrival).Transit.Ticks).Overlaps(new Span(from.UtcTicks, to.UtcTicks));

    /// <summary>Whether the visit, from the start of the inbound to the end of the outbound transit, overlaps the period.</summary>
    public bool VisitOverlaps(DateTimeOffset arrival, TimeSpan stay, DateTimeOffset from, DateTimeOffset to)
    {
        var transits = Transits.Of(arrival.UtcTicks, stay.Ticks, At(arrival).Transit.Ticks);
        return new Span(transits.Inbound.Start, transits.Outbound.End).Overlaps(new Span(from.UtcTicks, to.UtcTicks));
    }
}
