namespace SlackWater.Domain;

/// <summary>A stretch of time in UTC ticks that includes its start and excludes its end.</summary>
/// <remarks>Ticks instead of dates, so that transits next to the first or last possible date do not overflow.</remarks>
internal readonly record struct Period(long Start, long End)
{
    public static Period Of(Closure closure) => new(closure.From.UtcTicks, closure.To.UtcTicks);

    public bool Overlaps(Period other) => Math.Max(Start, other.Start) < Math.Min(End, other.End);

    public bool IsCloserThan(long gap, Period other) => Start < other.End + gap && other.Start < End + gap;
}
