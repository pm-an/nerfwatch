namespace SlackWater.Domain;

/// <summary>A day plan in the making. Every call has a berth and a step, or is left out.</summary>
internal sealed class DayPlanDraft
{
    private const int LeftOut = StepSet.None;

    // Finding the first free step costs about as much as looking at this many placed calls.
    private const int WorkToFindSlot = 10;

    private readonly DayPlanProblem _problem;
    private readonly WorkMeter _meter;
    private readonly int[] _steps;
    private readonly int[] _berths;
    private readonly ulong[] _blocked;

    public DayPlanDraft(DayPlanProblem problem, WorkMeter meter)
    {
        _problem = problem;
        _meter = meter;
        _steps = new int[problem.CallCount];
        _berths = new int[problem.CallCount];
        _blocked = new ulong[(problem.BerthCount + 1) * StepSet.Words];
        Array.Fill(_steps, LeftOut);
        Cost = Enumerable.Range(0, problem.CallCount).Sum(problem.CostOfLeavingOut);
    }

    private DayPlanDraft(DayPlanDraft other)
        : this(other._problem, other._meter) => CopyFrom(other);

    public int Cost { get; private set; }

    public bool IsLeftOut(int call) => _steps[call] == LeftOut;

    /// <summary>The number of steps before the present one: all of them when the call is left out.</summary>
    public int StepsToGain(int call) => IsLeftOut(call) ? SlotGrid.StepCount : _steps[call];

    /// <summary>When the ship arrives, or would like to when it is left out.</summary>
    public long ArrivalOf(int call) => _problem.ArrivalAt(call, IsLeftOut(call) ? 0 : _steps[call]);

    public DayPlanDraft Copy() => new(this);

    public void CopyFrom(DayPlanDraft other)
    {
        Array.Copy(other._steps, _steps, _steps.Length);
        Array.Copy(other._berths, _berths, _berths.Length);
        Cost = other.Cost;
    }

    public void Remove(int call)
    {
        Cost += _problem.CostOfLeavingOut(call) - _problem.CostOfStep(call, _steps[call]);
        _steps[call] = LeftOut;
    }

    /// <summary>Puts a call that is left out at its first free step, if it has one. Among equal berths <paramref name="random"/> decides.</summary>
    public void PlaceAtFirstFreeStep(int call, Random random)
    {
        FindBlockedSteps(call);
        var allowed = _problem.AllowedSteps(call);
        var (bestBerth, bestStep, equals) = (0, LeftOut, 0);
        for (var berth = 0; berth < _problem.BerthCount; berth++)
        {
            var step = StepSet.FirstFree(allowed, berth * StepSet.Words, _blocked, (berth + 1) * StepSet.Words);
            if (step == LeftOut || (bestStep != LeftOut && step > bestStep))
            {
                continue;
            }

            equals = step == bestStep ? equals + 1 : 1;
            if (random.Next(equals) == 0)
            {
                (bestBerth, bestStep) = (berth, step);
            }
        }

        if (bestStep != LeftOut)
        {
            Place(call, bestBerth, bestStep);
        }
    }

    /// <summary>Puts a call at a step and takes out every call that is in its way.</summary>
    public void Force(int call, int berth, int step)
    {
        if (!IsLeftOut(call))
        {
            Remove(call);
        }

        var clashes = _problem.ClashesWith(call, step);
        for (var other = 0; other < _steps.Length; other++)
        {
            if (!IsLeftOut(other) && IsInTheWay(other, berth, clashes))
            {
                Remove(other);
            }
        }

        Place(call, berth, step);
    }

    public IReadOnlyList<PlannedStay> ToStays() =>
        [.. Enumerable.Range(0, _steps.Length).Where(call => !IsLeftOut(call)).Select(call => _problem.ToStay(call, _berths[call], _steps[call]))];

    private bool IsInTheWay(int call, int berth, ulong[] clashes) =>
        StepSet.Contains(clashes, DayPlanProblem.ChannelOffset(call), _steps[call])
        || (_berths[call] == berth && StepSet.Contains(clashes, DayPlanProblem.BerthOffset(call), _steps[call]));

    /// <summary>Fills one set for the channel, followed by one for every berth.</summary>
    private void FindBlockedSteps(int call)
    {
        Array.Clear(_blocked);
        var work = WorkToFindSlot;
        for (var other = 0; other < _steps.Length; other++)
        {
            if (_steps[other] == LeftOut)
            {
                continue;
            }

            var clashes = _problem.ClashesWith(other, _steps[other]);
            StepSet.Unite(_blocked, 0, clashes, DayPlanProblem.ChannelOffset(call));
            StepSet.Unite(_blocked, (_berths[other] + 1) * StepSet.Words, clashes, DayPlanProblem.BerthOffset(call));
            work++;
        }

        _meter.Add(work);
    }

    private void Place(int call, int berth, int step)
    {
        Cost += _problem.CostOfStep(call, step) - _problem.CostOfLeavingOut(call);
        _steps[call] = step;
        _berths[call] = berth;
    }
}
