namespace SlackWater.Domain.DayPlanning;

/// <summary>The transits of the placed calls in order of time. No two of them overlap.</summary>
internal sealed class Channel(int capacity)
{
    private readonly long[] _starts = new long[capacity];
    private readonly long[] _ends = new long[capacity];
    private readonly int[] _calls = new int[capacity];

    public int Count { get; private set; }

    public int CallAt(int index) => _calls[index];

    /// <summary>The index of the first transit that ends after the moment.</summary>
    public int FirstEndingAfter(long moment)
    {
        var index = Array.BinarySearch(_ends, 0, Count, moment);
        return index < 0 ? ~index : index + 1;
    }

    public void Occupy(int call, long start, long end)
    {
        var index = FirstEndingAfter(start);
        Shift(index, index + 1);
        _starts[index] = start;
        _ends[index] = end;
        _calls[index] = call;
        Count++;
    }

    public void Release(long start)
    {
        var index = FirstEndingAfter(start);
        Shift(index + 1, index);
        Count--;
    }

    /// <summary>
    /// Zero when both transits of the option are free, otherwise the first arrival that gets past the transit in the way.
    /// The two indexes only move forward, so a search through later and later options under the same rules passes each transit once.
    /// </summary>
    public long ClearAt(Option option, ref int entry, ref int exit)
    {
        var (starts, ends, count) = (_starts, _ends, Count);
        while (entry < count && ends[entry] <= option.EntryStart)
        {
            entry++;
        }

        if (entry < count && starts[entry] < option.Arrival)
        {
            return ends[entry] + option.Arrival - option.EntryStart;
        }

        while (exit < count && ends[exit] <= option.Departure)
        {
            exit++;
        }

        return exit < count && starts[exit] < option.ExitEnd ? ends[exit] - option.Departure + option.Arrival : 0;
    }

    private void Shift(int from, int to)
    {
        var length = Count - from;
        Array.Copy(_starts, from, _starts, to, length);
        Array.Copy(_ends, from, _ends, to, length);
        Array.Copy(_calls, from, _calls, to, length);
    }
}
