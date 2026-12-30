namespace SlackWater.Domain.Planning;

/// <summary>Arrivals strictly between the two ends clash.</summary>
internal readonly record struct OpenRange(long After, long Before)
{
    public bool Contains(long arrival) => arrival > After && arrival < Before;
}

/// <summary>
/// The arrivals at which a ship clashes with another stay. The single-plan check and the day plan search both use these,
/// so they cannot disagree. Periods include their start and exclude their end.
/// </summary>
internal static class Clashes
{
    public const int ChannelRanges = 4;

    public static OpenRange Berth(long stay, long turnaround, in PlacedStay other) =>
        new(other.Arrival - stay - turnaround, other.Departure + turnaround);

    /// <summary>One range for each pair of an own transit and a transit of the other ship.</summary>
    public static void Channel(long stay, long transit, in PlacedStay other, Span<OpenRange> ranges)
    {
        var inboundStart = other.Arrival - other.Transit;
        var outboundEnd = other.Departure + other.Transit;
        ranges[0] = new(inboundStart, other.Arrival + transit);
        ranges[1] = new(other.Departure, outboundEnd + transit);
        ranges[2] = new(inboundStart - stay - transit, other.Arrival - stay);
        ranges[3] = new(other.Departure - stay - transit, outboundEnd - stay);
    }
}
