namespace SlackWater.Domain.DayPlanning;

/// <summary>A call with the arrivals open to it, split by the version of the rules in force.</summary>
internal sealed class PlannableCall
{
    public PlannableCall(DayCall call, HarbourRuleBook book, IReadOnlyList<Berth> berths)
    {
        Visit = call.Visit;
        Priority = call.Priority;
        var modes = new List<ArrivalMode>();
        for (var step = 0; step < ArrivalSteps.Count; step++)
        {
            var placed = book.Place(Visit, ArrivalSteps.ArrivalAt(Visit, step));
            if (!book.ChannelAllows(placed))
            {
                continue;
            }

            for (var berth = 0; berth < berths.Count; berth++)
            {
                if (book.BerthAllows(placed, berths[berth]))
                {
                    ModeFor(modes, placed.Rules, berths.Count).OpenSteps[berth][step] = true;
                }
            }
        }

        Modes = [.. modes];
        FirstOpenStep = modes.SelectMany(mode => mode.OpenSteps).Select(open => Array.IndexOf(open, true)).Where(step => step >= 0).DefaultIfEmpty().Min();
    }

    public Visit Visit { get; }

    public int Priority { get; }

    public ArrivalMode[] Modes { get; }

    /// <summary>The earliest step at any berth, when the call has one.</summary>
    public int FirstOpenStep { get; }

    public long LeftOutCost => (long)Priority * DayPlanCost.LeftOutMinutes;

    public long CostAt(int step) => (long)Priority * step * ArrivalSteps.MinutesPerStep;

    private ArrivalMode ModeFor(List<ArrivalMode> modes, HarbourRules rules, int berthCount)
    {
        if (modes.Count == 0 || modes[^1].Rules != rules)
        {
            modes.Add(new ArrivalMode(Visit, rules, berthCount));
        }

        return modes[^1];
    }
}
