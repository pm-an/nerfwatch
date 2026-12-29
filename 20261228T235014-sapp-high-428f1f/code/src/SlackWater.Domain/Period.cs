namespace SlackWater.Domain;

/// <summary>A stretch of time that includes its start and excludes its end.</summary>
/// <remarks>Counted in UTC ticks, because a visit at the edge of the calendar would overflow a date type.</remarks>
public readonly record struct Period(long Start, long End)
{
    public static Period Between(DateTimeOffset from, DateTimeOffset to) => new(from.UtcTicks, to.UtcTicks);

    public bool Overlaps(Period other) => Math.Max(Start, other.Start) < Math.Min(End, other.End);
}
