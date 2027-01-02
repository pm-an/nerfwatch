namespace SlackWater.Domain.Planning;

/// <summary>The durations of one version of the rules, in cells.</summary>
internal readonly record struct RuleCells(int Transit, int Turnaround);

/// <summary>A place in the plan. A visit that is left out has the place <see cref="None"/>.</summary>
internal readonly record struct Placement(int Berth, int Rules, int Arrival)
{
    public static readonly Placement None = new(-1, -1, -1);

    public bool IsNone => Arrival < 0;
}

/// <summary>The arrivals that the water, the closures and the fixed stays allow at one berth under one version of the rules.</summary>
internal sealed record BerthOption(int Berth, int Rules, int First, int Last, CellSet Arrivals);

/// <summary>A call as the search sees it. Options are in order of rule version, then in order of berth choice.</summary>
internal sealed record DayVisit(Visit Visit, int Priority, int Requested, int StayCells, int CellsPerStep, BerthOption[] Options)
{
    private static readonly int StepMinutes = (int)ArrivalSteps.Size.TotalMinutes;

    /// <summary>The cost when no other visit is in the way.</summary>
    public int LowestCost { get; } = Priority * StepMinutes * ((Options.Min(option => option.First) - Requested) / CellsPerStep);

    public int CostOf(Placement placement) =>
        Priority * (placement.IsNone ? DayPlanCost.LeftOutMinutes : StepMinutes * StepOf(placement));

    public int StepOf(Placement placement) => (placement.Arrival - Requested) / CellsPerStep;
}
