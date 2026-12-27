namespace SlackWater.Domain;

/// <summary>A period in UTC ticks that includes its start and excludes its end. Ticks cannot overflow at the edges of the calendar.</summary>
internal readonly record struct Interval(long Start, long End)
{
    public bool Overlaps(Interval other) => Math.Max(Start, other.Start) < Math.Min(End, other.End);

    public long GapTo(Interval other) => Math.Max(other.Start - End, Start - other.End);
}
