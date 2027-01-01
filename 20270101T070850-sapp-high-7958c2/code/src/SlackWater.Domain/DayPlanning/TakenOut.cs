namespace SlackWater.Domain.DayPlanning;

/// <summary>The calls that one step of the search takes out of the schedule, with what is needed to undo the step.</summary>
internal sealed class TakenOut(Schedule schedule, int callCount)
{
    private readonly int[] _calls = new int[callCount];
    private readonly double[] _ranks = new double[callCount];
    private readonly bool[] _contains = new bool[callCount];
    private readonly Placement?[] _before = new Placement?[callCount];

    public int Count { get; private set; }

    public int this[int index] => _calls[index];

    public void Add(int call)
    {
        if (_contains[call])
        {
            return;
        }

        _contains[call] = true;
        _before[call] = schedule.PlacementOf(call);
        _calls[Count++] = call;
        schedule.Remove(call);
    }

    public void SortBy(Func<int, double> rank)
    {
        for (var i = 0; i < Count; i++)
        {
            _ranks[i] = rank(_calls[i]);
        }

        Array.Sort(_ranks, _calls, 0, Count);
    }

    public void Undo()
    {
        for (var i = 0; i < Count; i++)
        {
            schedule.Remove(_calls[i]);
        }

        for (var i = 0; i < Count; i++)
        {
            if (_before[_calls[i]] is { } placement)
            {
                schedule.Place(_calls[i], placement);
            }
        }
    }

    public void Clear()
    {
        Count = 0;
        Array.Clear(_contains);
    }
}
