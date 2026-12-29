namespace SlackWater.Domain;

/// <summary>The periods during which one berth or the channel is taken, in order of time and never overlapping.</summary>
internal sealed class Timeline(int capacity)
{
    public const long Free = long.MinValue;

    private readonly long[] starts = new long[capacity];
    private readonly long[] ends = new long[capacity];
    private readonly long[] margins = new long[capacity];
    private readonly int[] owners = new int[capacity];

    public int Count { get; private set; }

    public int OwnerAt(int index) => owners[index];

    public void Add(int owner, Period period, long margin)
    {
        var index = ~Array.BinarySearch(starts, 0, Count, period.Start);
        MakeRoomAt(starts, index);
        MakeRoomAt(ends, index);
        MakeRoomAt(margins, index);
        MakeRoomAt(owners, index);
        starts[index] = period.Start;
        ends[index] = period.End;
        margins[index] = margin;
        owners[index] = owner;
        Count++;
    }

    public void Remove(Period period)
    {
        var index = Array.BinarySearch(starts, 0, Count, period.Start);
        Count--;
        CloseGapAt(starts, index);
        CloseGapAt(ends, index);
        CloseGapAt(margins, index);
        CloseGapAt(owners, index);
    }

    public void CopyFrom(Timeline other)
    {
        Count = other.Count;
        Array.Copy(other.starts, starts, Count);
        Array.Copy(other.ends, ends, Count);
        Array.Copy(other.margins, margins, Count);
        Array.Copy(other.owners, owners, Count);
    }

    /// <summary>
    /// The moment from which the wanted period no longer meets the first taken one, or <see cref="Free"/>. The larger
    /// margin of the two keeps them apart. The cursor may be used again as long as the wanted period only moves forward.
    /// </summary>
    public long TakenUntil(long from, long to, long margin, ref int cursor)
    {
        while (cursor < Count)
        {
            var gap = Math.Max(margin, margins[cursor]);
            var release = ends[cursor] + gap;
            if (release > from)
            {
                return starts[cursor] - gap < to ? release : Free;
            }

            cursor++;
        }

        return Free;
    }

    private void MakeRoomAt<T>(T[] items, int index) => Array.Copy(items, index, items, index + 1, Count - index);

    private void CloseGapAt<T>(T[] items, int index) => Array.Copy(items, index + 1, items, index, Count - index);
}
