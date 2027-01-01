namespace SlackWater.Domain.DayPlanning;

/// <summary>The placements made so far, kept so that the first free option of a call is found quickly.</summary>
internal sealed class Schedule
{
    private const int WorkPerPlacement = 8;

    private readonly CallOptions[] _calls;
    private readonly Placement?[] _placements;
    private readonly int[][] _berths;
    private readonly int[] _berthCounts;

    public Schedule(CallOptions[] calls, int berthCount)
    {
        _calls = calls;
        _placements = new Placement?[calls.Length];
        _berths = [.. Enumerable.Range(0, berthCount).Select(_ => new int[calls.Length])];
        _berthCounts = new int[berthCount];
        Channel = new Channel(2 * calls.Length);
        Cost = calls.Sum(call => call.CostOfLeavingOut);
    }

    public Channel Channel { get; }

    public int BerthCount => _berths.Length;

    public int Cost { get; private set; }

    /// <summary>A count of the steps taken, which bounds the work without reading a clock.</summary>
    public long Work { get; private set; }

    public Placement? PlacementOf(int call) => _placements[call];

    public void Place(int call, Placement placement)
    {
        var (option, berth) = (placement.Option, placement.Berth);
        Work += WorkPerPlacement;
        _placements[call] = placement;
        Cost += option.Cost - _calls[call].CostOfLeavingOut;
        Channel.Occupy(call, option.EntryStart, option.Arrival);
        Channel.Occupy(call, option.Departure, option.ExitEnd);
        _berths[berth][_berthCounts[berth]++] = call;
    }

    public void Remove(int call)
    {
        if (_placements[call] is not { } placement)
        {
            return;
        }

        var (option, berth) = (placement.Option, placement.Berth);
        _placements[call] = null;
        Cost += _calls[call].CostOfLeavingOut - option.Cost;
        Channel.Release(option.EntryStart);
        Channel.Release(option.Departure);
        var calls = _berths[berth];
        calls[Array.IndexOf(calls, call)] = calls[--_berthCounts[berth]];
    }

    /// <summary>
    /// The first free placement from an option on that costs no more than the limit.
    /// <paramref name="berthOffset"/> decides which of several free berths it takes.
    /// </summary>
    public Placement? FirstFree(int call, int from, int berthOffset, double costLimit)
    {
        var candidate = _calls[call];
        var options = candidate.Options;
        var (entry, exit) = (0, 0);
        for (var index = from; index < options.Length && options[index].Cost <= costLimit;)
        {
            Work++;
            var option = options[index];
            var clearAt = Channel.ClearAt(option, ref entry, ref exit);
            if (clearAt == 0)
            {
                clearAt = BerthClearAt(option, berthOffset, out var berth);
                if (clearAt == 0)
                {
                    return new Placement(option, berth);
                }
            }

            index = Math.Max(index + 1, Math.Min(option.RunEnd, candidate.FirstFrom(clearAt)));
            if (index == option.RunEnd)
            {
                // Rules with a longer transit can start the next entry before this one.
                (entry, exit) = (0, 0);
            }
        }

        return null;
    }

    /// <summary>Zero when a berth is free, otherwise the first arrival at which one of them can be.</summary>
    private long BerthClearAt(Option option, int berthOffset, out int berth)
    {
        var berths = option.Berths;
        var clearAt = long.MaxValue;
        for (var i = 0; i < berths.Length; i++)
        {
            berth = berths[(i + berthOffset) % berths.Length];
            var berthClearAt = ClearAt(option, berth);
            if (berthClearAt == 0)
            {
                return 0;
            }

            clearAt = Math.Min(clearAt, berthClearAt);
        }

        berth = -1;
        return clearAt;
    }

    private long ClearAt(Option option, int berth)
    {
        var calls = _berths[berth];
        var count = _berthCounts[berth];
        Work += count;
        for (var i = 0; i < count; i++)
        {
            var other = _placements[calls[i]]!.Option;
            if (option.SharesBerthTimeWith(other))
            {
                return other.Departure + Math.Max(option.Turnaround, other.Turnaround);
            }
        }

        return 0;
    }
}
