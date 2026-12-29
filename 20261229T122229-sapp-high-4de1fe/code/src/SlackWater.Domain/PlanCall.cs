namespace SlackWater.Domain;

/// <summary>Consecutive arrival steps of one call that fall under the same transit and turnaround times.</summary>
internal readonly record struct RuleRun(int First, int Last, long Transit, long Turnaround);

/// <summary>A call with every arrival step and berth that the fixed harbour allows.</summary>
internal sealed class PlanCall
{
    private PlanCall(DayCall call, int berthCount)
    {
        Call = call;
        Requested = call.Visit.RequestedArrival.UtcTicks;
        Stay = call.Visit.Stay.Ticks;
        Fits = new ulong[berthCount * StepSet.Words];
        EarliestStep = -1;
    }

    public DayCall Call { get; }

    public long Requested { get; }

    public long Stay { get; }

    /// <summary>One step set for each berth.</summary>
    public ulong[] Fits { get; }

    public List<RuleRun> Runs { get; } = [];

    public int EarliestStep { get; private set; }

    public bool CanBePlaced => EarliestStep >= 0;

    public long CostAt(int step) => (long)Call.Priority * (step < 0 ? DayPlanCost.LeftOutMinutes : step * PlanningGrid.StepMinutes);

    public RuleRun RunAt(int step)
    {
        var index = 0;
        while (Runs[index].Last < step)
        {
            index++;
        }

        return Runs[index];
    }

    /// <summary>The first step from there on that the fixed harbour allows at the berth.</summary>
    public int? NextFit(int berth, int from)
    {
        for (var step = from; step <= PlanningGrid.LastStep; step++)
        {
            if (StepSet.Contains(Fits, berth, step))
            {
                return step;
            }
        }

        return null;
    }

    public static PlanCall For(HarbourModel harbour, DayCall call)
    {
        var planCall = new PlanCall(call, harbour.Berths.Count);
        for (var step = 0; step <= PlanningGrid.LastStep; step++)
        {
            planCall.Assess(harbour, step);
        }

        return planCall;
    }

    private void Assess(HarbourModel harbour, int step)
    {
        var approach = harbour.Approach(Call.Visit, Requested + (step * PlanningGrid.StepTicks));
        Extend(step, approach.Movement.Transit, approach.Rules.Turnaround.Ticks);
        for (var berth = 0; berth < harbour.Berths.Count; berth++)
        {
            if (harbour.Check(approach, harbour.Berths[berth]) == Broken.None)
            {
                StepSet.Add(Fits, berth, step);
                EarliestStep = CanBePlaced ? EarliestStep : step;
            }
        }
    }

    private void Extend(int step, long transit, long turnaround)
    {
        if (Runs.Count > 0 && Runs[^1].Transit == transit && Runs[^1].Turnaround == turnaround)
        {
            Runs[^1] = Runs[^1] with { Last = step };
        }
        else
        {
            Runs.Add(new RuleRun(step, step, transit, turnaround));
        }
    }
}
