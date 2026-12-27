using SlackWater.Domain.Planning;

namespace SlackWater.Domain.DayPlanning;

/// <summary>Everything the search needs to know about one call, worked out once: where the water, the closures and the fixed stays let it go.</summary>
internal sealed class CallOptions
{
    private readonly long[] arrivals = new long[PlanningGrid.StepCount];
    private readonly long[] transits = new long[PlanningGrid.StepCount];
    private readonly long[] turnarounds = new long[PlanningGrid.StepCount];
    private readonly int[] nextRulesStep = new int[PlanningGrid.StepCount];
    private readonly int[][] nextOpenStep;
    private readonly int[] nextOpenAnywhere;

    public CallOptions(Harbour harbour, IReadOnlyList<Berth> berths, DayCall call)
    {
        Visit = call.Visit;
        StayTicks = call.Visit.Stay.Ticks;
        CostPerStep = (long)call.Priority * PlanningGrid.StepMinutes;
        LeftOutCost = (long)call.Priority * DayPlanCost.LeftOutMinutes;
        FillRules(harbour);
        nextOpenStep = [.. OpenSteps(harbour, berths).Select(NextOpenSteps)];
        nextOpenAnywhere = [.. Enumerable.Range(0, PlanningGrid.StepCount + 1).Select(step => nextOpenStep.Min(steps => steps[step]))];
    }

    public Visit Visit { get; }

    public long StayTicks { get; }

    public long CostPerStep { get; }

    public long LeftOutCost { get; }

    /// <summary>The cost a berth takes off the plan when the call gets its earliest step.</summary>
    public long MostSaved => LeftOutCost - (FirstOpenStep * CostPerStep);

    /// <summary>The earliest step that fits when no other call is planned, or the step count when none does.</summary>
    public int FirstOpenStep => nextOpenAnywhere[0];

    public long ArrivalAt(int step) => arrivals[step];

    public long TransitAt(int step) => transits[step];

    public long TurnaroundAt(int step) => turnarounds[step];

    /// <summary>The first step from the given one that is open at the berth, or the step count when there is none.</summary>
    public int NextOpenStep(int berth, int step) => nextOpenStep[berth][step];

    /// <summary>The first step from the given one that is open at any berth, or the step count when there is none.</summary>
    public int NextOpenStep(int step) => nextOpenAnywhere[step];

    /// <summary>The first later step that arrives at the given moment or after it, but no further than the next version of the rules.</summary>
    public int StepAfterWaitingUntil(int step, long moment)
    {
        var steps = (moment - arrivals[step] + PlanningGrid.StepTicks - 1) / PlanningGrid.StepTicks;
        return (int)Math.Min(step + Math.Max(steps, 1), nextRulesStep[step]);
    }

    private static int[] NextOpenSteps(bool[] isOpen)
    {
        var next = new int[PlanningGrid.StepCount + 1];
        next[PlanningGrid.StepCount] = PlanningGrid.StepCount;
        for (var step = PlanningGrid.StepCount - 1; step >= 0; step--)
        {
            next[step] = isOpen[step] ? step : next[step + 1];
        }

        return next;
    }

    private void FillRules(Harbour harbour)
    {
        var nextStep = PlanningGrid.StepCount;
        HarbourRules? later = null;
        for (var step = PlanningGrid.StepCount - 1; step >= 0; step--)
        {
            arrivals[step] = PlanningGrid.ArrivalAt(Visit, step);
            var rules = harbour.RulesAt(arrivals[step]);
            nextStep = later is null || ReferenceEquals(rules, later) ? nextStep : step + 1;
            later = rules;
            transits[step] = rules.Transit.Ticks;
            turnarounds[step] = rules.Turnaround.Ticks;
            nextRulesStep[step] = nextStep;
        }
    }

    private bool[][] OpenSteps(Harbour harbour, IReadOnlyList<Berth> berths)
    {
        var isOpen = berths.Select(_ => new bool[PlanningGrid.StepCount]).ToArray();
        for (var step = 0; step < PlanningGrid.StepCount; step++)
        {
            if (harbour.FairwayViolations(Visit, arrivals[step]).Any())
            {
                continue;
            }

            for (var berth = 0; berth < berths.Count; berth++)
            {
                isOpen[berth][step] = !harbour.BerthViolations(Visit, berths[berth], arrivals[step]).Any();
            }
        }

        return isOpen;
    }
}
