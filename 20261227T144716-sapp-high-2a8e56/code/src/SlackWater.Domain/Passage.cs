namespace SlackWater.Domain;

/// <summary>When a ship uses the channel and the berth.</summary>
internal readonly record struct Passage(Period Entry, Period Stay, Period Exit)
{
    public Period Whole => new(Entry.From, Exit.To);

    public static Passage At(long arrival, TimeSpan stay, TimeSpan transit)
    {
        var departure = arrival + stay.Ticks;
        return new Passage(
            new Period(arrival - transit.Ticks, arrival),
            new Period(arrival, departure),
            new Period(departure, departure + transit.Ticks));
    }

    public bool MeetsInChannel(Passage other) => MovesDuring(other.Entry) || MovesDuring(other.Exit);

    public bool MovesDuring(Period period) => Entry.Overlaps(period) || Exit.Overlaps(period);
}
