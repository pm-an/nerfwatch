namespace SlackWater.Domain.DayPlanning;

/// <summary>What is known before any call has a place: the arrivals that fit around everything that is fixed.</summary>
internal sealed class DayPlanProblem
{
    private readonly Harbour _harbour;

    public DayPlanProblem(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        _harbour = new Harbour(state);
        Berths = [.. state.Berths];
        Candidates = [.. calls.Select(CandidateFor).OfType<Candidate>()];
    }

    public Berth[] Berths { get; }

    /// <summary>The calls that fit somewhere. A call without any place is left out whatever the others do.</summary>
    public Candidate[] Candidates { get; }

    public Passage PassageOf(int candidate, int step)
    {
        var visit = Candidates[candidate].Visit;
        return _harbour.PassageOf(SearchWindow.ArrivalAt(visit, step), visit.Stay);
    }

    public TimeSpan TurnaroundOf(int candidate, int step) =>
        _harbour.RulesAt(SearchWindow.ArrivalAt(Candidates[candidate].Visit, step)).Turnaround;

    private Candidate? CandidateFor(DayCall call)
    {
        var openSteps = OpenStepsOf(call.Visit);
        var firstStep = Enumerable.Range(0, Berths.Length)
            .Min(berth => StepSet.FirstFrom(openSteps, berth * StepSet.WordCount, 0));
        return firstStep is null ? null : new Candidate(call, [.. RulePeriodsOf(call.Visit)], openSteps, firstStep.Value);
    }

    private IEnumerable<RulePeriod> RulePeriodsOf(Visit visit)
    {
        var from = 0;
        while (from < SearchWindow.StepCount)
        {
            var rules = _harbour.RulesAt(SearchWindow.ArrivalAt(visit, from));
            var to = from + 1;
            while (to < SearchWindow.StepCount && _harbour.RulesAt(SearchWindow.ArrivalAt(visit, to)) == rules)
            {
                to++;
            }

            yield return new RulePeriod(from, to, rules);
            from = to;
        }
    }

    private ulong[] OpenStepsOf(Visit visit)
    {
        var open = new ulong[Berths.Length * StepSet.WordCount];
        for (var step = 0; step < SearchWindow.StepCount; step++)
        {
            var arrival = SearchWindow.ArrivalAt(visit, step);
            var rules = _harbour.RulesAt(arrival);
            var passage = Passage.At(arrival, visit.Stay, rules.Transit);
            if (!_harbour.AllowsPassage(passage, visit, rules))
            {
                continue;
            }

            for (var berth = 0; berth < Berths.Length; berth++)
            {
                if (_harbour.AllowsStay(Berths[berth], passage, visit, rules))
                {
                    StepSet.Add(open.AsSpan(berth * StepSet.WordCount), step);
                }
            }
        }

        return open;
    }
}
