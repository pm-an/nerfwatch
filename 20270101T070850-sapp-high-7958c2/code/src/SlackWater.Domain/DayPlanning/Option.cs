namespace SlackWater.Domain.DayPlanning;

/// <summary>
/// An arrival that the tide, the closures and the fixed stays allow, with the berths it may use.
/// Plain fields of ticks, because the search reads them many millions of times.
/// </summary>
internal sealed class Option(int step, int cost, VisitTimes times, HarbourRules rules, int[] berths)
{
    public readonly int Step = step;
    public readonly int Cost = cost;
    public readonly long EntryStart = times.Entry.Start;
    public readonly long Arrival = times.Stay.Start;
    public readonly long Departure = times.Stay.End;
    public readonly long ExitEnd = times.Exit.End;
    public readonly long Turnaround = rules.Turnaround.Ticks;
    public readonly int[] Berths = berths;

    /// <summary>The index of the first later option with other berths or other rules.</summary>
    public int RunEnd;

    public bool BelongsWith(Option next) =>
        Arrival - EntryStart == next.Arrival - next.EntryStart
        && Turnaround == next.Turnaround
        && Berths.AsSpan().SequenceEqual(next.Berths);

    public bool SharesChannelWith(Option other) =>
        (EntryStart < other.Arrival && other.EntryStart < Arrival)
        || (EntryStart < other.ExitEnd && other.Departure < Arrival)
        || (Departure < other.Arrival && other.EntryStart < ExitEnd)
        || (Departure < other.ExitEnd && other.Departure < ExitEnd);

    public bool SharesBerthTimeWith(Option other)
    {
        var turnaround = Math.Max(Turnaround, other.Turnaround);
        return other.Arrival < Departure + turnaround && Arrival < other.Departure + turnaround;
    }
}
