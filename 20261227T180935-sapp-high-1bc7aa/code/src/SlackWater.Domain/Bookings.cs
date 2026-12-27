namespace SlackWater.Domain;

/// <summary>Periods in which a berth or the channel is taken, in order of time and never overlapping.</summary>
internal sealed class Bookings(int capacity, long widestMargin)
{
    private readonly long[] _starts = new long[capacity];
    private readonly long[] _ends = new long[capacity];
    private readonly long[] _margins = new long[capacity];
    private int _count;

    /// <summary>The start itself when the period is free, otherwise the first moment after the booking in its way.</summary>
    public long FreeFrom(long start, long end, long margin)
    {
        for (var index = FirstEndingAfter(start - widestMargin); index < _count && _starts[index] < end + widestMargin; index++)
        {
            var gap = Math.Max(margin, _margins[index]);
            if (_starts[index] < end + gap && _ends[index] + gap > start)
            {
                return _ends[index] + gap;
            }
        }

        return start;
    }

    /// <summary>The first later start at which a period of this length would touch a booking, so that no time is lost between the two.</summary>
    public long NextTouch(long start, long length)
    {
        var index = FirstEndingAfter(start);
        if (index == _count)
        {
            return long.MaxValue;
        }

        var before = _starts[index] - length;
        return before > start ? before : _ends[index];
    }

    public void Add(long start, long end, long margin)
    {
        var index = FirstEndingAfter(start);
        MoveTail(index, index + 1);
        _starts[index] = start;
        _ends[index] = end;
        _margins[index] = margin;
        _count++;
    }

    public void Remove(long start)
    {
        var index = Array.BinarySearch(_starts, 0, _count, start);
        MoveTail(index + 1, index);
        _count--;
    }

    public void CopyFrom(Bookings other)
    {
        _count = other._count;
        Array.Copy(other._starts, _starts, _count);
        Array.Copy(other._ends, _ends, _count);
        Array.Copy(other._margins, _margins, _count);
    }

    private void MoveTail(int from, int to)
    {
        Array.Copy(_starts, from, _starts, to, _count - from);
        Array.Copy(_ends, from, _ends, to, _count - from);
        Array.Copy(_margins, from, _margins, to, _count - from);
    }

    private int FirstEndingAfter(long moment)
    {
        var low = 0;
        var high = _count;
        while (low < high)
        {
            var middle = (low + high) / 2;
            if (_ends[middle] > moment)
            {
                high = middle;
            }
            else
            {
                low = middle + 1;
            }
        }

        return low;
    }
}
