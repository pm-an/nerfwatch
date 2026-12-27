namespace SlackWater.Domain.DayPlanning;

/// <summary>The steps at which one berth can take a call, next to the fixed stays alone.</summary>
internal sealed record BerthOption(int Berth, StepSet Open);

/// <summary>The berth options of a call for the arrivals that fall under one version of the rules.</summary>
internal sealed record RulesOptions(long Transit, long Turnaround, IReadOnlyList<BerthOption> Berths);

/// <summary>Everything about a call that stays the same while the other calls move around.</summary>
internal sealed class CallOptions
{
    private CallOptions(DayCall call, IReadOnlyList<RulesOptions> options)
    {
        Call = call;
        Options = options;
        OpenCount = options.Sum(option => option.Berths.Sum(berth => berth.Open.Count));
    }

    public DayCall Call { get; }

    public IReadOnlyList<RulesOptions> Options { get; }

    public int OpenCount { get; }

    public long LeftOutCost => (long)Call.Priority * DayPlanCost.LeftOutMinutes;

    public long CostAt(int step) => (long)Call.Priority * step * ArrivalSteps.Minutes;

    public static CallOptions Find(Harbour harbour, DayCall call)
    {
        var byRules = new Dictionary<HarbourRules, StepSet[]>();
        for (var step = 0; step < ArrivalSteps.Count; step++)
        {
            var passage = harbour.PassageOf(call.Visit, ArrivalSteps.ArrivalAt(call.Visit, step));
            if (harbour.CheckPassage(call.Visit, passage) != Violations.None)
            {
                continue;
            }

            for (var berth = 0; berth < harbour.Berths.Count; berth++)
            {
                if (harbour.CheckBerth(call.Visit, passage, harbour.Berths[berth]) == Violations.None)
                {
                    OpenSets(byRules, passage.Rules, harbour.Berths.Count)[berth].Add(step);
                }
            }
        }

        return new CallOptions(call, [.. byRules.Select(entry => ToOptions(entry.Key, entry.Value))]);
    }

    private static StepSet[] OpenSets(Dictionary<HarbourRules, StepSet[]> byRules, HarbourRules rules, int berths)
    {
        if (!byRules.TryGetValue(rules, out var sets))
        {
            sets = [.. Enumerable.Range(0, berths).Select(_ => new StepSet())];
            byRules.Add(rules, sets);
        }

        return sets;
    }

    private static RulesOptions ToOptions(HarbourRules rules, StepSet[] open) => new(
        rules.Transit.Ticks,
        rules.Turnaround.Ticks,
        [.. open.Select((set, berth) => new BerthOption(berth, set)).Where(option => option.Open.Count > 0)]);
}
