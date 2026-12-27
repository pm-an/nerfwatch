namespace SlackWater.Domain;

/// <summary>Stays that never overlap, in order of time: the use of the channel or of one berth.</summary>
internal sealed class Lane(int capacity)
{
    public const long Free = long.MinValue;

    private readonly long[] starts = new long[capacity];
    private readonly long[] ends = new long[capacity];
    private readonly long[] gaps = new long[capacity];
    private readonly int[] calls = new int[capacity];
    private int count;

    public void CopyFrom(Lane other)
    {
        count = other.count;
        Array.Copy(other.starts, starts, count);
        Array.Copy(other.ends, ends, count);
        Array.Copy(other.gaps, gaps, count);
        Array.Copy(other.calls, calls, count);
    }

    public void Add(long start, long end, long gap, int call)
    {
        var index = FirstEndingAfter(start);
        Shift(index, index + 1, count - index);
        starts[index] = start;
        ends[index] = end;
        gaps[index] = gap;
        calls[index] = call;
        count++;
    }

    public void Remove(int call)
    {
        var index = Array.IndexOf(calls, call, 0, count);
        count--;
        Shift(index + 1, index, count - index);
    }

    /// <summary>
    /// <see cref="Free"/>, or the moment before which the first stay in the way certainly blocks.
    /// It leaves out the gap of the asker, which can be shorter for a later arrival.
    /// </summary>
    public long FreeFrom(long from, long to, long gap)
    {
        var index = FirstInTheWay(from, to, gap);
        return index < 0 ? Free : ends[index] + gaps[index];
    }

    /// <summary>The call of the first stay in the way, or -1.</summary>
    public int FirstIn(long from, long to, long gap)
    {
        var index = FirstInTheWay(from, to, gap);
        return index < 0 ? -1 : calls[index];
    }

    public long EndBefore(long moment)
    {
        var index = FirstEndingAfter(moment);
        return index == 0 ? 0 : ends[index - 1];
    }

    private int FirstInTheWay(long from, long to, long gap)
    {
        var next = FirstEndingAfter(from);
        if (next > 0 && ends[next - 1] + Math.Max(gap, gaps[next - 1]) > from)
        {
            return next - 1;
        }

        return next < count && starts[next] < to + Math.Max(gap, gaps[next]) ? next : -1;
    }

    private int FirstEndingAfter(long moment)
    {
        var index = Array.BinarySearch(ends, 0, count, moment);
        return index < 0 ? ~index : index + 1;
    }

    private void Shift(int from, int to, int length)
    {
        Array.Copy(starts, from, starts, to, length);
        Array.Copy(ends, from, ends, to, length);
        Array.Copy(gaps, from, gaps, to, length);
        Array.Copy(calls, from, calls, to, length);
    }
}
