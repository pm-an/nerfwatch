namespace SlackWater.Domain.Planning;

/// <summary>The times of a visit in ticks.</summary>
internal readonly record struct TicksTimes(long Arrival, long Departure, long Transit)
{
    public static TicksTimes Of(long arrival, long stay, long transit) => new(arrival, arrival + stay, transit);

    public bool SharesChannelWith(TicksTimes other) =>
        Overlap(Arrival - Transit, Arrival, other) || Overlap(Departure, Departure + Transit, other);

    private static bool Overlap(long from, long to, TicksTimes other) =>
        (from < other.Arrival && other.Arrival - other.Transit < to)
        || (from < other.Departure + other.Transit && other.Departure < to);
}
