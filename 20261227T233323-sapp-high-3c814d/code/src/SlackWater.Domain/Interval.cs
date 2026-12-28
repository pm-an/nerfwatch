namespace SlackWater.Domain;

/// <summary>Ticks from Start up to but not including End. Ticks cannot overflow near the calendar limits.</summary>
internal readonly record struct Interval(long Start, long End)
{
    public bool Overlaps(Interval other) => Start < other.End && other.Start < End;
}
