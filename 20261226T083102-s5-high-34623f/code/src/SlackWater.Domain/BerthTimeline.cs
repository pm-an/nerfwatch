namespace SlackWater.Domain;

/// <summary>The stays at one berth, in order of arrival.</summary>
internal sealed class BerthTimeline(int capacity)
{
    private readonly long[] _starts = new long[capacity];
    private readonly long[] _ends = new long[capacity];
    private readonly long[] _turnarounds = new long[capacity];
    private int _count;

    public void Add(long start, long end, long turnaround)
    {
        var index = _count;
        while (index > 0 && _starts[index - 1] > start)
        {
            _starts[index] = _starts[index - 1];
            _ends[index] = _ends[index - 1];
            _turnarounds[index] = _turnarounds[index - 1];
            index--;
        }

        _starts[index] = start;
        _ends[index] = end;
        _turnarounds[index] = turnaround;
        _count++;
    }

    public void Remove(long start)
    {
        var index = Array.BinarySearch(_starts, 0, _count, start);
        _count--;
        for (; index < _count; index++)
        {
            _starts[index] = _starts[index + 1];
            _ends[index] = _ends[index + 1];
            _turnarounds[index] = _turnarounds[index + 1];
        }
    }

    /// <summary>The first arrival, not before the given one, that leaves both ships of every pair their turnaround.</summary>
    public long FreeFrom(long arrival, long stay, long turnaround)
    {
        var starts = _starts;
        var ends = _ends;
        var turnarounds = _turnarounds;
        var count = _count;
        for (var index = 0; index < count; index++)
        {
            var gap = turnarounds[index];
            if (gap < turnaround)
            {
                gap = turnaround;
            }

            var free = ends[index] + gap;
            if (free > arrival && starts[index] < arrival + stay + gap)
            {
                arrival = free;
            }
        }

        return arrival;
    }

    public void CopyFrom(BerthTimeline other)
    {
        _count = other._count;
        Array.Copy(other._starts, _starts, _count);
        Array.Copy(other._ends, _ends, _count);
        Array.Copy(other._turnarounds, _turnarounds, _count);
    }
}
