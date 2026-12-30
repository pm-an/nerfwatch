namespace SlackWater.Domain;

/// <summary>The stays added at one berth, in no particular order, with their times in cells.</summary>
internal sealed class BerthQueue(int capacity)
{
    private readonly int[] _ships = new int[capacity];
    private readonly int[] _starts = new int[capacity];
    private readonly int[] _ends = new int[capacity];
    private readonly int[] _turnarounds = new int[capacity];
    private int _count;

    public void Add(int ship, int start, int end, int turnaround)
    {
        _ships[_count] = ship;
        _starts[_count] = start;
        _ends[_count] = end;
        _turnarounds[_count] = turnaround;
        _count++;
    }

    public void Remove(int ship)
    {
        var index = Array.IndexOf(_ships, ship, 0, _count);
        _count--;
        _ships[index] = _ships[_count];
        _starts[index] = _starts[_count];
        _ends[index] = _ends[_count];
        _turnarounds[index] = _turnarounds[_count];
    }

    /// <summary>How many cells later a stay has to start to pass one that is in its way, or 0 when it fits.</summary>
    public int Delay(int start, int end, int turnaround)
    {
        for (var index = 0; index < _count; index++)
        {
            var gap = _turnarounds[index] > turnaround ? _turnarounds[index] : turnaround;
            if (start < _ends[index] + gap && _starts[index] < end + gap)
            {
                return _ends[index] + gap - start;
            }
        }

        return 0;
    }
}
