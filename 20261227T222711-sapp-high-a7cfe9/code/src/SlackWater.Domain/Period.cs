namespace SlackWater.Domain;

/// <summary>A stretch of UTC ticks that includes its start and excludes its end.</summary>
internal readonly record struct Period(long Start, long End)
{
    public bool Overlaps(Period other) => Math.Max(Start, other.Start) < Math.Min(End, other.End);
}
