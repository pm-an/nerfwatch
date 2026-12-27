namespace SlackWater.Domain;

/// <summary>A stretch of time in UTC ticks that includes its start and excludes its end.</summary>
internal readonly record struct Span(long Start, long End)
{
    public bool Overlaps(Span other) => Start < other.End && other.Start < End;
}

/// <summary>The two times a visit is in the channel.</summary>
internal readonly record struct Transits(Span Inbound, Span Outbound)
{
    public static Transits Of(long arrival, long stay, long transit) =>
        new(new Span(arrival - transit, arrival), new Span(arrival + stay, arrival + stay + transit));

    public bool Overlaps(Span span) => Inbound.Overlaps(span) || Outbound.Overlaps(span);

    public bool Overlaps(Transits other) => Overlaps(other.Inbound) || Overlaps(other.Outbound);
}
