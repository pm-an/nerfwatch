namespace SlackWater.Domain.DayPlanning;

/// <summary>A call at a berth from one arrival step on.</summary>
internal sealed class Placement(LaidOption option, int berth, int step)
{
    public readonly LaidOption Option = option;
    public readonly int Berth = berth;
    public readonly int Step = step;
    public readonly long Entry = option.Source.EntryAt(step);
    public readonly long Exit = option.Source.ExitAt(step);
    public readonly long Transit = option.Source.Transit;

    public bool SharesChannelWith(Placement other) =>
        Meets(Entry, other, other.Entry) || Meets(Entry, other, other.Exit)
        || Meets(Exit, other, other.Entry) || Meets(Exit, other, other.Exit);

    private bool Meets(long start, Placement other, long otherStart) =>
        new TimeRange(start, start + Transit).Overlaps(new TimeRange(otherStart, otherStart + other.Transit));
}
