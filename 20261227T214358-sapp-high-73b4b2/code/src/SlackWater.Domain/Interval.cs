namespace SlackWater.Domain;

/// <summary>A span of time that includes its start and excludes its end.</summary>
internal readonly record struct Interval(DateTimeOffset Start, DateTimeOffset End)
{
    public bool Overlaps(Interval other) =>
        (Start > other.Start ? Start : other.Start) < (End < other.End ? End : other.End);
}

internal readonly record struct VisitTimes(Interval Inbound, Interval Stay, Interval Outbound)
{
    public static VisitTimes Of(DateTimeOffset arrival, TimeSpan stay, TimeSpan transit)
    {
        var departure = Instants.Add(arrival, stay);
        return new VisitTimes(
            new Interval(Instants.Add(arrival, -transit), arrival),
            new Interval(arrival, departure),
            new Interval(departure, Instants.Add(departure, transit)));
    }

    public bool TransitsOverlap(Interval span) => Inbound.Overlaps(span) || Outbound.Overlaps(span);

    public bool TransitsOverlap(VisitTimes other) => TransitsOverlap(other.Inbound) || TransitsOverlap(other.Outbound);
}
