namespace SlackWater.Domain.Planning;

/// <summary>A span of UTC ticks that includes its start and excludes its end. Ticks cannot overflow near the first and last year.</summary>
internal readonly record struct Period(long Start, long End)
{
    public static Period Of(Closure closure) => new(closure.From.UtcTicks, closure.To.UtcTicks);

    public bool Overlaps(Period other) => Math.Max(Start, other.Start) < Math.Min(End, other.End);
}
