namespace SlackWater.Domain;

/// <summary>
/// The harbour as the search sees it: which steps each call may take on its own, and which steps two calls keep from
/// each other. Every answer comes from <see cref="Harbour"/> and <see cref="VisitTimes"/>, so no rule is written twice.
/// </summary>
internal sealed class DayPlanProblem
{
    private readonly Harbour _harbour;

    public DayPlanProblem(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        _harbour = new Harbour(state);
        Calls = calls;
        OpenSteps = [.. calls.Select(call => OpenStepsOf(call.Visit))];
        var phases = new List<Phase>();
        Phases = [.. calls.Select(call => AddPhases(call.Visit, phases))];
        Conflicts = [.. phases.Select(mine => phases.Select(theirs => ConflictOf(mine, theirs)).ToArray())];
    }

    public IReadOnlyList<DayCall> Calls { get; }

    public IReadOnlyList<Berth> Berths => _harbour.BerthsByPreference;

    /// <summary>Per call and berth the steps that hold against everything that is fixed.</summary>
    public StepSet[][] OpenSteps { get; }

    /// <summary>Per call the stretches of steps that fall under one version of the rules.</summary>
    public Phase[][] Phases { get; }

    /// <summary>What a call in the first phase cannot take when another is placed in the second phase, by phase id.</summary>
    public PhaseConflict?[][] Conflicts { get; }

    /// <summary>What a plan costs less because a call is placed at this step.</summary>
    public long SavingAt(int call, int step) =>
        Calls[call].Priority * (long)(DayPlanCost.LeftOutMinutes - (step * ArrivalSteps.MinutesPerStep));

    /// <summary>The first step a call could take if it were the only one, or null when it has no place at all.</summary>
    public int? FirstOpenStep(int call)
    {
        var first = OpenSteps[call].Min(open => open.First);
        return first < ArrivalSteps.Count ? first : null;
    }

    private StepSet[] OpenStepsOf(Visit visit)
    {
        var open = Berths.Select(_ => new StepSet()).ToArray();
        for (var step = 0; step < ArrivalSteps.Count; step++)
        {
            var times = _harbour.TimesOf(ArrivalSteps.Ticks(visit, step), visit.Stay);
            if (_harbour.BrokenChannelRules(visit, times).Any())
            {
                continue;
            }

            for (var berth = 0; berth < open.Length; berth++)
            {
                if (!_harbour.BrokenBerthRules(visit, Berths[berth], times).Any())
                {
                    open[berth].Add(step);
                }
            }
        }

        return open;
    }

    private Phase[] AddPhases(Visit visit, List<Phase> phases)
    {
        var firstId = phases.Count;
        for (var step = 0; step < ArrivalSteps.Count; step++)
        {
            var rules = _harbour.RulesAt(ArrivalSteps.Ticks(visit, step));
            if (phases.Count > firstId && phases[^1].Rules == rules)
            {
                phases[^1] = phases[^1] with { LastStep = step };
            }
            else
            {
                phases.Add(new Phase(phases.Count, visit, rules, step, step));
            }
        }

        return [.. phases.Skip(firstId)];
    }

    private static PhaseConflict? ConflictOf(Phase mine, Phase theirs)
    {
        if (mine.Visit.CallId == theirs.Visit.CallId)
        {
            return null;
        }

        var lead = mine.Visit.RequestedArrival.UtcTicks - theirs.Visit.RequestedArrival.UtcTicks;
        var (myTimes, theirTimes) = (mine.Times, theirs.Times);
        StepRange[] channel =
        [
            StepRange.Overlapping(myTimes.TransitIn, theirTimes.TransitIn, lead),
            StepRange.Overlapping(myTimes.TransitIn, theirTimes.TransitOut, lead),
            StepRange.Overlapping(myTimes.TransitOut, theirTimes.TransitIn, lead),
            StepRange.Overlapping(myTimes.TransitOut, theirTimes.TransitOut, lead),
        ];
        var turnaround = Math.Max(mine.Rules.Turnaround.Ticks, theirs.Rules.Turnaround.Ticks);
        var berth = StepRange.Overlapping(myTimes.Stay.Widen(turnaround), theirTimes.Stay, lead);
        var conflict = new PhaseConflict([.. channel.Where(range => range.CanMatch)], berth);
        return conflict.CanMatch ? conflict : null;
    }
}
