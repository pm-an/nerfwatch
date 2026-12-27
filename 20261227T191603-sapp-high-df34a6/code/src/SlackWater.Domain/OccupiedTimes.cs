namespace SlackWater.Domain;

/// <summary>The times at which the channel or a berth is in use, in order and without overlap.</summary>
internal sealed class OccupiedTimes(int capacity)
{
    private readonly long[] starts = new long[capacity];
    private readonly long[] ends = new long[capacity];
    private readonly long[] gaps = new long[capacity];
    private int count;

    public void CopyFrom(OccupiedTimes other)
    {
        count = other.count;
        Array.Copy(other.starts, starts, count);
        Array.Copy(other.ends, ends, count);
        Array.Copy(other.gaps, gaps, count);
    }

    /// <param name="start">When the use begins.</param>
    /// <param name="end">When the use ends.</param>
    /// <param name="gap">The time that has to stay free before and after it.</param>
    public void Add(long start, long end, long gap)
    {
        var index = ~Array.BinarySearch(starts, 0, count, start);
        Array.Copy(starts, index, starts, index + 1, count - index);
        Array.Copy(ends, index, ends, index + 1, count - index);
        Array.Copy(gaps, index, gaps, index + 1, count - index);
        starts[index] = start;
        ends[index] = end;
        gaps[index] = gap;
        count++;
    }

    public void Remove(long start)
    {
        var index = Array.BinarySearch(starts, 0, count, start);
        count--;
        Array.Copy(starts, index + 1, starts, index, count - index);
        Array.Copy(ends, index + 1, ends, index, count - index);
        Array.Copy(gaps, index + 1, gaps, index, count - index);
    }

    /// <summary>
    /// The start itself when the stretch from there is free, else the first start that clears the use in its way.
    /// The cursor remembers the place in the list, because the next question is almost always about a time close by.
    /// </summary>
    public long NextStart(ref int cursor, long start, long length, long gap)
    {
        var index = cursor;
        while (index > 0 && ends[index - 1] + (gaps[index - 1] > gap ? gaps[index - 1] : gap) > start)
        {
            index--;
        }

        while (index < count && ends[index] + (gaps[index] > gap ? gaps[index] : gap) <= start)
        {
            index++;
        }

        cursor = index;
        if (index == count)
        {
            return start;
        }

        var apart = gaps[index] > gap ? gaps[index] : gap;
        return starts[index] < start + length + apart ? ends[index] + apart : start;
    }
}
