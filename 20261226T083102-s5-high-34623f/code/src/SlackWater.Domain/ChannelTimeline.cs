namespace SlackWater.Domain;

/// <summary>The transits in the channel. They never overlap, so one order serves both their starts and their ends.</summary>
internal sealed class ChannelTimeline(int capacity)
{
    private readonly long[] _starts = new long[capacity];
    private readonly long[] _ends = new long[capacity];
    private int _count;

    public void Add(long start, long end)
    {
        var index = FirstEndingAfter(end);
        Array.Copy(_starts, index, _starts, index + 1, _count - index);
        Array.Copy(_ends, index, _ends, index + 1, _count - index);
        _starts[index] = start;
        _ends[index] = end;
        _count++;
    }

    public void Remove(long start)
    {
        var index = Array.BinarySearch(_starts, 0, _count, start);
        _count--;
        Array.Copy(_starts, index + 1, _starts, index, _count - index);
        Array.Copy(_ends, index + 1, _ends, index, _count - index);
    }

    /// <summary>The first arrival, in whole steps from the given one, with both transits clear. Later than the last one when there is none.</summary>
    public long FirstClear(long arrival, long last, long stay, long transit)
    {
        const long step = DayPlanLimits.StepTicks;
        var starts = _starts;
        var ends = _ends;
        var count = _count;
        var inbound = FirstEndingAfter(arrival - transit);
        var outbound = FirstEndingAfter(arrival + stay);
        while (arrival <= last)
        {
            long wait;
            if (inbound < count && starts[inbound] < arrival)
            {
                wait = ends[inbound] + transit - arrival;
            }
            else if (outbound < count && starts[outbound] < arrival + stay + transit)
            {
                wait = ends[outbound] - stay - arrival;
            }
            else
            {
                break;
            }

            arrival += (wait + step - 1) / step * step;
            while (inbound < count && ends[inbound] <= arrival - transit)
            {
                inbound++;
            }

            while (outbound < count && ends[outbound] <= arrival + stay)
            {
                outbound++;
            }
        }

        return arrival;
    }

    public void CopyFrom(ChannelTimeline other)
    {
        _count = other._count;
        Array.Copy(other._starts, _starts, _count);
        Array.Copy(other._ends, _ends, _count);
    }

    private int FirstEndingAfter(long moment)
    {
        var index = Array.BinarySearch(_ends, 0, _count, moment);
        return index < 0 ? ~index : index + 1;
    }
}
