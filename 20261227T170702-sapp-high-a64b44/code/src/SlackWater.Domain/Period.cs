namespace SlackWater.Domain;

/// <summary>A stretch of time in UTC ticks. The start belongs to it, the end does not.</summary>
/// <remarks>Ticks instead of dates: adding a stay to a date near the end of the calendar would overflow.</remarks>
internal readonly record struct Period(long Start, long End)
{
    public bool Overlaps(Period other) => Math.Max(Start, other.Start) < Math.Min(End, other.End);
}
