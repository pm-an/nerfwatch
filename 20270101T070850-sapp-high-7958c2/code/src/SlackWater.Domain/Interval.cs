namespace SlackWater.Domain;

/// <summary>
/// A period in UTC ticks that includes its start and excludes its end.
/// Ticks leave room past the last calendar day, so a visit at the edge of the calendar does not overflow.
/// </summary>
public readonly record struct Interval(long Start, long End)
{
    public static Interval Between(DateTimeOffset from, DateTimeOffset to) => new(from.UtcTicks, to.UtcTicks);

    public bool Overlaps(Interval other) => Start < other.End && other.Start < End;
}
