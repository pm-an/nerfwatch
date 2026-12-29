namespace SlackWater.Domain;

internal readonly record struct Placement(int Step, int Berth, Movement Movement, long Turnaround)
{
    public static Placement None { get; } = new(-1, -1, default, 0);

    public bool IsPlaced => Step >= 0;
}

/// <summary>The stays a plan adds so far, and the search for the earliest room for one more.</summary>
internal sealed class Schedule
{
    private const double WaitShare = 0.15;
    private const int LongestWait = 24;

    private readonly PlanCall[] _calls;
    private readonly int _berthCount;
    private readonly ulong[] _channel = new ulong[StepSet.Words];
    private readonly ulong[] _berths;
    private readonly Placement[] _placements;

    public Schedule(PlanCall[] calls, int berthCount)
    {
        _calls = calls;
        _berthCount = berthCount;
        _berths = new ulong[berthCount * StepSet.Words];
        _placements = new Placement[calls.Length];
        Array.Fill(_placements, Placement.None);
        Cost = calls.Sum(call => call.CostAt(-1));
    }

    public long Cost { get; private set; }

    /// <summary>A measure of the computing done, which stands in for a clock.</summary>
    public long Work { get; private set; }

    public Placement this[int call] => _placements[call];

    /// <summary>
    /// Places the call at its earliest free step, if it has one. A random source makes the choice less greedy: it picks
    /// among equally early berths, and now and then lets the call wait for a later step.
    /// </summary>
    public void Insert(int call, Random? random)
    {
        var planCall = _calls[call];
        if (!planCall.CanBePlaced)
        {
            return;
        }

        Block(planCall);
        var (step, berth) = Earliest(planCall, random);
        if (berth < 0)
        {
            return;
        }

        if (random?.NextDouble() < WaitShare)
        {
            var from = Math.Min(step + 1 + random.Next(LongestWait), PlanningGrid.LastStep);
            var later = StepSet.FirstFree(planCall.Fits, _channel, _berths, berth, from, PlanningGrid.LastStep);
            step = later < 0 ? step : later;
        }

        Place(call, step, berth);
    }

    private (int Step, int Berth) Earliest(PlanCall planCall, Random? random)
    {
        var (bestStep, bestBerth, equals) = (PlanningGrid.LastStep, -1, 0);
        for (var berth = 0; berth < _berthCount; berth++)
        {
            var step = StepSet.FirstFree(planCall.Fits, _channel, _berths, berth, 0, bestStep);
            if (step < 0)
            {
                continue;
            }

            equals = bestBerth >= 0 && step == bestStep ? equals + 1 : 1;
            if (equals == 1 || random?.Next(equals) == 0)
            {
                (bestStep, bestBerth) = (step, berth);
            }
        }

        return (bestStep, bestBerth);
    }

    public void Place(int call, int step, int berth)
    {
        var planCall = _calls[call];
        var run = planCall.RunAt(step);
        var arrival = planCall.Requested + (step * PlanningGrid.StepTicks);
        var movement = new Movement(arrival, arrival + planCall.Stay, run.Transit);
        _placements[call] = new Placement(step, berth, movement, run.Turnaround);
        Cost += planCall.CostAt(step) - planCall.CostAt(-1);
    }

    public void Remove(int call)
    {
        var planCall = _calls[call];
        Cost += planCall.CostAt(-1) - planCall.CostAt(_placements[call].Step);
        _placements[call] = Placement.None;
    }

    public Placement[] Snapshot() => [.. _placements];

    public void SaveTo(Placement[] target)
    {
        Work += _placements.Length;
        _placements.CopyTo(target, 0);
    }

    public void Restore(Placement[] source, long cost)
    {
        Work += _placements.Length;
        source.CopyTo(_placements, 0);
        Cost = cost;
    }

    private void Block(PlanCall call)
    {
        Array.Clear(_channel);
        Array.Clear(_berths);
        Work += 12;
        foreach (var other in _placements)
        {
            if (!other.IsPlaced)
            {
                continue;
            }

            Work++;
            foreach (var run in call.Runs)
            {
                Block(call, run, other);
            }
        }
    }

    // Each interval is open and relative to the requested arrival: arriving inside it would break a rule.
    private void Block(PlanCall call, RuleRun run, Placement other)
    {
        var arrival = other.Movement.Arrival - call.Requested;
        var departure = other.Movement.Departure - call.Requested;
        var turnaround = Math.Max(run.Turnaround, other.Turnaround);
        var (mine, theirs, stay) = (run.Transit, other.Movement.Transit, call.Stay);

        BlockBetween(_berths, other.Berth, run, arrival - stay - turnaround, departure + turnaround);
        if (mine > 0 && theirs > 0)
        {
            BlockBetween(_channel, 0, run, arrival - theirs, arrival + mine);
            BlockBetween(_channel, 0, run, departure, departure + theirs + mine);
            BlockBetween(_channel, 0, run, arrival - theirs - stay - mine, arrival - stay);
            BlockBetween(_channel, 0, run, departure - stay - mine, departure + theirs - stay);
        }
    }

    private static void BlockBetween(ulong[] bits, int set, RuleRun run, long after, long before)
    {
        if (before <= 0 || after >= PlanningGrid.LastStep * PlanningGrid.StepTicks)
        {
            return;
        }

        var first = after < 0 ? run.First : Math.Max(run.First, (int)(after / PlanningGrid.StepTicks) + 1);
        var last = (int)Math.Min(run.Last, (before - 1) / PlanningGrid.StepTicks);
        if (first <= last)
        {
            StepSet.AddRange(bits, set, first, last);
        }
    }
}
