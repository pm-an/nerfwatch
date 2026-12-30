namespace SlackWater.Domain;

/// <summary>The stays added so far, in a form that answers quickly where another ship still fits.</summary>
internal sealed class DayPlanTimetable
{
    public const int LeftOut = -1;

    private readonly DayPlanCandidate[] _candidates;
    private readonly int _cellsPerStep;
    private readonly int _shortestTransit;

    // For each cell the end of the transit that uses the channel there, or 0 when the channel is free.
    private readonly int[] _channelBusyUntil;
    private readonly BerthQueue[] _queues;
    private readonly int[][] _berthNumbers;

    public DayPlanTimetable(DayPlanCandidate[] candidates, HarbourState state, CellGrid grid)
    {
        _candidates = candidates;
        _cellsPerStep = grid.CellsPerStep;
        _shortestTransit = Math.Max(1, state.Rules.Min(rules => grid.CellsFor(rules.Transit.Ticks)));
        _channelBusyUntil = new int[grid.Count];
        _queues = [.. state.Berths.Select(_ => new BerthQueue(candidates.Length))];
        var codes = state.Berths.Select(berth => berth.Code).ToList();
        _berthNumbers = Array.ConvertAll(
            candidates,
            candidate => Array.ConvertAll(candidate.Berths, berth => codes.IndexOf(berth.Code)));
        Step = new int[candidates.Length];
        Berth = new int[candidates.Length];
        Array.Fill(Step, LeftOut);
    }

    /// <summary>The chosen arrival step of each ship, or <see cref="LeftOut"/>.</summary>
    public int[] Step { get; }

    /// <summary>The chosen berth of each ship as an index in its own list of berths.</summary>
    public int[] Berth { get; }

    /// <summary>Slots examined and stays moved so far: a measure of the time spent that is the same on every machine.</summary>
    public long Work { get; private set; }

    /// <summary>Counts work that is done outside the timetable.</summary>
    public void AddWork(int amount) => Work += amount;

    public void Place(int ship, int step, int berth)
    {
        Work++;
        Step[ship] = step;
        Berth[ship] = berth;
        var candidate = _candidates[ship];
        _queues[_berthNumbers[ship][berth]].Add(
            ship,
            candidate.StayStart[step],
            candidate.StayEnd[step],
            candidate.Turnaround[step]);
        MarkChannel(candidate, step, isBusy: true);
    }

    public void Remove(int ship)
    {
        Work++;
        _queues[_berthNumbers[ship][Berth[ship]]].Remove(ship);
        MarkChannel(_candidates[ship], Step[ship], isBusy: false);
        Step[ship] = LeftOut;
    }

    /// <summary>The first step from a given one on at which the ship fits at the berth, or null when there is none before the limit.</summary>
    public int? FirstFit(int ship, int berth, int from, int limit)
    {
        var candidate = _candidates[ship];
        var next = candidate.NextStep[berth];
        var queue = _queues[_berthNumbers[ship][berth]];
        var (wayInStart, wayInEnd) = (candidate.WayInStart, candidate.WayInEnd);
        var (stayStart, stayEnd) = (candidate.StayStart, candidate.StayEnd);
        var (wayOutStart, wayOutEnd) = (candidate.WayOutStart, candidate.WayOutEnd);
        var turnaround = candidate.Turnaround;
        var step = next[from];
        while (step < limit)
        {
            Work++;
            var delay = queue.Delay(stayStart[step], stayEnd[step], turnaround[step]);
            if (delay == 0)
            {
                delay = ChannelDelay(wayInStart[step], wayInEnd[step]);
            }

            if (delay == 0)
            {
                delay = ChannelDelay(wayOutStart[step], wayOutEnd[step]);
            }

            if (delay == 0)
            {
                return step;
            }

            step = next[Math.Min(next.Length - 1, step + ((delay + _cellsPerStep - 1) / _cellsPerStep))];
        }

        return null;
    }

    /// <summary>
    /// The step at which one of the four ends of a ship's transits falls together with one of another ship's.
    /// It is counted from a step whose times are known and can lie outside the possible steps.
    /// </summary>
    public int StepBeside(int ship, int knownStep, int end, int other, int otherEnd)
    {
        var distance = TransitEnd(other, Step[other], otherEnd) - TransitEnd(ship, knownStep, end);
        return knownStep + (int)Math.Ceiling((double)distance / _cellsPerStep);
    }

    /// <summary>True when a ship cannot have this place because of where another one is.</summary>
    public bool IsInTheWay(int other, int ship, int step, int berth)
    {
        var mine = _candidates[ship];
        var theirs = _candidates[other];
        var otherStep = Step[other];
        var wayIn = new Period(mine.WayInStart[step], mine.WayInEnd[step]);
        var wayOut = new Period(mine.WayOutStart[step], mine.WayOutEnd[step]);
        var otherWayIn = new Period(theirs.WayInStart[otherStep], theirs.WayInEnd[otherStep]);
        var otherWayOut = new Period(theirs.WayOutStart[otherStep], theirs.WayOutEnd[otherStep]);
        if (wayIn.Overlaps(otherWayIn) || wayIn.Overlaps(otherWayOut) || wayOut.Overlaps(otherWayIn) || wayOut.Overlaps(otherWayOut))
        {
            return true;
        }

        var stay = new Period(mine.StayStart[step], mine.StayEnd[step]);
        var otherStay = new Period(theirs.StayStart[otherStep], theirs.StayEnd[otherStep]);
        return _berthNumbers[ship][berth] == _berthNumbers[other][Berth[other]]
            && stay.IsCloserThan(Math.Max(mine.Turnaround[step], theirs.Turnaround[otherStep]), otherStay);
    }

    /// <summary>How many cells later a transit has to start to pass the one in its way, or 0 when the channel is free.</summary>
    private int ChannelDelay(int start, int end)
    {
        for (var cell = start; cell < end; cell += _shortestTransit)
        {
            if (_channelBusyUntil[cell] > 0)
            {
                return _channelBusyUntil[cell] - start;
            }
        }

        return end > start && _channelBusyUntil[end - 1] > 0 ? _channelBusyUntil[end - 1] - start : 0;
    }

    private int TransitEnd(int ship, int step, int end) => end switch
    {
        0 => _candidates[ship].WayInStart[step],
        1 => _candidates[ship].WayInEnd[step],
        2 => _candidates[ship].WayOutStart[step],
        _ => _candidates[ship].WayOutEnd[step],
    };

    private void MarkChannel(DayPlanCandidate candidate, int step, bool isBusy)
    {
        var (inStart, inEnd) = (candidate.WayInStart[step], candidate.WayInEnd[step]);
        var (outStart, outEnd) = (candidate.WayOutStart[step], candidate.WayOutEnd[step]);
        Array.Fill(_channelBusyUntil, isBusy ? inEnd : 0, inStart, inEnd - inStart);
        Array.Fill(_channelBusyUntil, isBusy ? outEnd : 0, outStart, outEnd - outStart);
    }
}
