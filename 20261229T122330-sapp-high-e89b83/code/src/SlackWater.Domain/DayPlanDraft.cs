namespace SlackWater.Domain;

/// <summary>A plan in the making: a berth and a step for every placed call.</summary>
internal sealed class DayPlanDraft
{
    private const int LeftOut = -1;

    private readonly DayPlanProblem _problem;
    private readonly int[] _steps;
    private readonly int[] _berths;
    private readonly int[] _phases;
    private readonly StepSet _blockedChannel = new();
    private readonly StepSet[] _blockedBerths;

    public DayPlanDraft(DayPlanProblem problem)
    {
        _problem = problem;
        _steps = new int[problem.Calls.Count];
        _berths = new int[problem.Calls.Count];
        _phases = new int[problem.Calls.Count];
        Array.Fill(_steps, LeftOut);
        _blockedBerths = [.. problem.Berths.Select(_ => new StepSet())];
        Cost = problem.Calls.Sum(call => (long)call.Priority * DayPlanCost.LeftOutMinutes);
    }

    public long Cost { get; private set; }

    /// <summary>How many pairs of calls were compared, the measure of how long a search takes.</summary>
    public long Work { get; private set; }

    public bool IsPlaced(int call) => _steps[call] != LeftOut;

    /// <summary>The step of a placed call; a call that is left out counts from its requested arrival.</summary>
    public int StepOf(int call) => Math.Max(_steps[call], 0);

    public void CopyFrom(DayPlanDraft other)
    {
        Array.Copy(other._steps, _steps, _steps.Length);
        Array.Copy(other._berths, _berths, _berths.Length);
        Array.Copy(other._phases, _phases, _phases.Length);
        Cost = other.Cost;
    }

    public void Remove(int call)
    {
        Cost += _problem.SavingAt(call, _steps[call]);
        _steps[call] = LeftOut;
    }

    /// <summary>Gives a call the first step that is still free at any berth. Leaves it out when there is none.</summary>
    public void PlaceAtFirstFreeStep(int call)
    {
        ClearBlockedSteps();
        foreach (var phase in _problem.Phases[call])
        {
            BlockTakenSteps(phase);
            var limit = phase.LastStep + 1;
            var berth = FindBerth(_problem.OpenSteps[call], limit, out var step);
            if (step < limit)
            {
                Place(call, berth, step, phase);
                return;
            }
        }
    }

    /// <summary>Puts a call in an open place and takes out every call in its way.</summary>
    public void PushIn(int call, int berth, int step, List<int> removed)
    {
        var phase = Array.Find(_problem.Phases[call], phase => step <= phase.LastStep)!;
        var conflicts = _problem.Conflicts[phase.Id];
        for (var other = 0; other < _steps.Length; other++)
        {
            if (IsPlaced(other) && conflicts[_phases[other]]?.Forbids(step - _steps[other], _berths[other] == berth) == true)
            {
                Remove(other);
                removed.Add(other);
            }
        }

        Place(call, berth, step, phase);
    }

    public IReadOnlyList<PlannedStay> ToStays() =>
        [.. Enumerable.Range(0, _steps.Length).Where(IsPlaced).Select(ToStay)];

    private PlannedStay ToStay(int call)
    {
        var visit = _problem.Calls[call].Visit;
        return new PlannedStay(visit.CallId, _problem.Berths[_berths[call]].Code, ArrivalSteps.Arrival(visit, _steps[call]), visit.Stay);
    }

    private void Place(int call, int berth, int step, Phase phase)
    {
        _steps[call] = step;
        _berths[call] = berth;
        _phases[call] = phase.Id;
        Cost -= _problem.SavingAt(call, step);
    }

    private int FindBerth(StepSet[] openSteps, int limit, out int step)
    {
        var best = 0;
        step = limit;
        for (var berth = 0; berth < openSteps.Length; berth++)
        {
            var first = openSteps[berth].FirstOutside(_blockedChannel, _blockedBerths[berth], step);
            if (first < step)
            {
                (best, step) = (berth, first);
            }
        }

        return best;
    }

    private void ClearBlockedSteps()
    {
        _blockedChannel.Clear();
        foreach (var blocked in _blockedBerths)
        {
            blocked.Clear();
        }
    }

    private void BlockTakenSteps(Phase phase)
    {
        var (firstStep, lastStep) = (phase.FirstStep, phase.LastStep);
        var conflicts = _problem.Conflicts[phase.Id];
        for (var other = 0; other < _steps.Length; other++)
        {
            var step = _steps[other];
            if (step == LeftOut || conflicts[_phases[other]] is not { } conflict)
            {
                continue;
            }

            foreach (var range in conflict.Channel)
            {
                _blockedChannel.AddRange(step + range.First, step + range.Last, firstStep, lastStep);
            }

            var berth = conflict.Berth;
            _blockedBerths[_berths[other]].AddRange(step + berth.First, step + berth.Last, firstStep, lastStep);
        }

        Work += _steps.Length;
    }
}
