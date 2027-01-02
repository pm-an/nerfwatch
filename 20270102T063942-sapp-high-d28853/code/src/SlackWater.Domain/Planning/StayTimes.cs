namespace SlackWater.Domain;

/// <summary>
/// The moments of one stay in UTC ticks. Ticks cannot overflow the way dates at the ends of the calendar can.
/// Every span includes its start and excludes its end.
/// </summary>
internal readonly record struct StayTimes(long Arrival, long Departure, long Transit)
{
    public long Start => Arrival - Transit;

    public long End => Departure + Transit;

    public bool TransitOverlaps(long from, long to) =>
        Overlap(Start, Arrival, from, to) || Overlap(Departure, End, from, to);

    public bool TransitOverlaps(StayTimes other) =>
        TransitOverlaps(other.Start, other.Arrival) || TransitOverlaps(other.Departure, other.End);

    public bool CrowdsBerth(StayTimes other, long turnaround) =>
        Arrival < other.Departure + turnaround && other.Arrival < Departure + turnaround;

    private static bool Overlap(long firstFrom, long firstTo, long secondFrom, long secondTo) =>
        firstFrom < secondTo && secondFrom < firstTo;
}
