namespace SlackWater.Domain;

internal readonly record struct VisitTimes(long Arrival, long Departure, long Transit, long Turnaround)
{
    public Interval Inbound => new(Arrival - Transit, Arrival);

    public Interval Stay => new(Arrival, Departure);

    public Interval Outbound => new(Departure, Departure + Transit);

    public Interval Whole => new(Inbound.Start, Outbound.End);

    public bool TransitsOverlap(Interval other) => Inbound.Overlaps(other) || Outbound.Overlaps(other);
}
