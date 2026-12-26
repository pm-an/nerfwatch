namespace SlackWater.Domain;

/// <summary>The transits of the placed ships in order of time. They never overlap.</summary>
internal sealed class ChannelTimetable(int capacity)
{
    public readonly long[] From = new long[capacity];
    public readonly long[] To = new long[capacity];
    public readonly int[] Ships = new int[capacity];
    public int Count;

    public int FirstEndingAfter(long time)
    {
        var match = Array.BinarySearch(To, 0, Count, time);
        return FirstEndingAfter(time, match >= 0 ? match : ~match);
    }

    /// <summary>The same search from a position that is probably close, which saves most of the steps.</summary>
    public int FirstEndingAfter(long time, int guess)
    {
        var index = guess;
        while (index > 0 && To[index - 1] > time)
        {
            index--;
        }

        while (index < Count && To[index] <= time)
        {
            index++;
        }

        return index;
    }

    public void Add(long from, long to, int ship)
    {
        var index = FirstEndingAfter(from);
        Move(index, index + 1);
        From[index] = from;
        To[index] = to;
        Ships[index] = ship;
        Count++;
    }

    public void Remove(long from, int ship)
    {
        var index = Math.Min(FirstEndingAfter(from), Count - 1);
        while (Ships[index] != ship)
        {
            index--;
        }

        Move(index + 1, index);
        Count--;
    }

    private void Move(int source, int target)
    {
        var length = Count - source;
        Array.Copy(From, source, From, target, length);
        Array.Copy(To, source, To, target, length);
        Array.Copy(Ships, source, Ships, target, length);
    }
}
