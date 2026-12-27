namespace SlackWater.Domain;

/// <summary>The three parts of a visit: in through the channel, alongside, and out again.</summary>
internal readonly record struct VisitTimes(TimeRange Entry, TimeRange Stay, TimeRange Exit)
{
    public TimeRange Whole => new(Entry.From, Exit.To);

    public bool PassesDuring(TimeRange range) => Entry.Overlaps(range) || Exit.Overlaps(range);

    public bool SharesChannelWith(VisitTimes other) => PassesDuring(other.Entry) || PassesDuring(other.Exit);
}
