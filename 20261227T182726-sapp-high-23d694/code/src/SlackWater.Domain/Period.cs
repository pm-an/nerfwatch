namespace SlackWater.Domain;

/// <summary>
/// A stretch of time in UTC ticks that includes its start and excludes its end. Ticks leave room to look past the last
/// moment a <see cref="DateTimeOffset"/> can hold.
/// </summary>
internal readonly record struct Period(long Start, long End)
{
    public static Period Of(Closure closure) => new(closure.From.UtcTicks, closure.To.UtcTicks);

    public bool Overlaps(Period other) => Start < other.End && other.Start < End;

    public Period Widen(long ticks) => new(Start - ticks, End + ticks);
}
