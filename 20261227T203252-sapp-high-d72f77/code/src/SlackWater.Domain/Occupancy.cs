namespace SlackWater.Domain;

/// <summary>Stretches of time that do not overlap, kept in order: the channel, or one berth.</summary>
internal sealed class Occupancy(int capacity, long widestGap)
{
    private readonly long[] starts = new long[capacity];
    private readonly long[] ends = new long[capacity];
    private readonly long[] gaps = new long[capacity];
    private int count;

    public void Add(long start, long end, long gap)
    {
        var found = Array.BinarySearch(starts, 0, count, start);
        var at = found < 0 ? ~found : found;
        Array.Copy(starts, at, starts, at + 1, count - at);
        Array.Copy(ends, at, ends, at + 1, count - at);
        Array.Copy(gaps, at, gaps, at + 1, count - at);
        (starts[at], ends[at], gaps[at]) = (start, end, gap);
        count++;
    }

    public void Remove(long start)
    {
        var at = Array.BinarySearch(starts, 0, count, start);
        count--;
        Array.Copy(starts, at + 1, starts, at, count - at);
        Array.Copy(ends, at + 1, ends, at, count - at);
        Array.Copy(gaps, at + 1, gaps, at, count - at);
    }

    /// <summary>
    /// Finds a stretch closer to [from, to) than the larger of both gaps. Gives its end and its own gap.
    /// </summary>
    public bool Clashes(long from, long to, long gap, out long end, out long otherGap)
    {
        var low = 0;
        var high = count;
        while (low < high)
        {
            var middle = (low + high) / 2;
            if (ends[middle] + widestGap > from)
            {
                high = middle;
            }
            else
            {
                low = middle + 1;
            }
        }

        for (var i = low; i < count && starts[i] < to + widestGap; i++)
        {
            var needed = gaps[i] > gap ? gaps[i] : gap;
            if (from < ends[i] + needed && starts[i] < to + needed)
            {
                (end, otherGap) = (ends[i], gaps[i]);
                return true;
            }
        }

        (end, otherGap) = (0, 0);
        return false;
    }
}
