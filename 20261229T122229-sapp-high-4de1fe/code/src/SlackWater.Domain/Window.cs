namespace SlackWater.Domain;

/// <summary>A half-open period in UTC ticks. Ticks never overflow where calendar arithmetic would.</summary>
internal readonly record struct Window(long Start, long End)
{
    public static Window Of(DateTimeOffset from, DateTimeOffset to) => new(from.UtcTicks, to.UtcTicks);

    public bool Overlaps(Window other) =>
        Start < End && other.Start < other.End && Start < other.End && other.Start < End;
}
