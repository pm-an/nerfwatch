namespace SlackWater.Domain;

/// <summary>A half-open period in UTC ticks, so that arithmetic near the ends of the calendar cannot overflow.</summary>
internal readonly record struct Period(long Start, long End)
{
    public bool Overlaps(Period other) => Start < other.End && other.Start < End;
}
