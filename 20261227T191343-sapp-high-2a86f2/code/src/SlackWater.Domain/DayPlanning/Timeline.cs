namespace SlackWater.Domain.DayPlanning;

/// <summary>Spans in order of time that never overlap, each with the time that must stay free around it.</summary>
internal sealed class Timeline(int capacity)
{
    /// <summary>The answer of <see cref="BlockedUntil"/> when nothing is in the way. A nullable would cost a third of the search.</summary>
    public const long Free = long.MinValue;

    private readonly long[] starts = new long[capacity];
    private readonly long[] ends = new long[capacity];
    private readonly long[] margins = new long[capacity];
    private int count;

    /// <summary>The moment from which the span that is in the way leaves room, or <see cref="Free"/>.</summary>
    public long BlockedUntil(long start, long end, long margin)
    {
        // Spans are apart by at least their margins, so of the earlier ones only the last can still reach over the start.
        for (var index = Math.Max(IndexIn(ends, start) - 1, 0); index < count; index++)
        {
            var apart = Math.Max(margin, margins[index]);
            var release = ends[index] + apart;
            if (release > start)
            {
                return starts[index] < end + apart ? release : Free;
            }
        }

        return Free;
    }

    public void Add(long start, long end, long margin)
    {
        var index = IndexIn(starts, start);
        Array.Copy(starts, index, starts, index + 1, count - index);
        Array.Copy(ends, index, ends, index + 1, count - index);
        Array.Copy(margins, index, margins, index + 1, count - index);
        (starts[index], ends[index], margins[index]) = (start, end, margin);
        count++;
    }

    public void Remove(long start)
    {
        var index = IndexIn(starts, start);
        count--;
        Array.Copy(starts, index + 1, starts, index, count - index);
        Array.Copy(ends, index + 1, ends, index, count - index);
        Array.Copy(margins, index + 1, margins, index, count - index);
    }

    public void CopyFrom(Timeline other)
    {
        Array.Copy(other.starts, starts, other.count);
        Array.Copy(other.ends, ends, other.count);
        Array.Copy(other.margins, margins, other.count);
        count = other.count;
    }

    private int IndexIn(long[] moments, long moment)
    {
        var index = Array.BinarySearch(moments, 0, count, moment);
        return index >= 0 ? index : ~index;
    }
}
