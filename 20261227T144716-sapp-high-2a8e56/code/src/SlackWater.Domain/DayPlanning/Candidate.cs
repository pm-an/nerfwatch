namespace SlackWater.Domain.DayPlanning;

/// <summary>A call that has at least one place, with everything about it that does not depend on the other calls.</summary>
/// <param name="Call">The call itself.</param>
/// <param name="RulePeriods">The arrival steps grouped by the rules in force.</param>
/// <param name="OpenSteps">The steps that fit the fixed harbour, one step set per berth after another.</param>
/// <param name="FirstStep">The first open step at any berth.</param>
internal sealed record Candidate(DayCall Call, RulePeriod[] RulePeriods, ulong[] OpenSteps, int FirstStep)
{
    public Visit Visit => Call.Visit;

    public long LeftOutCost { get; } = DayPlanCost.OfLeavingOut(Call.Priority);

    public long LowestCost => CostAt(FirstStep);

    public long CostAt(int step) => DayPlanCost.OfWaiting(Call.Priority, SearchWindow.StepMinutes * step);
}

/// <summary>The steps from the first up to but not including the last during which the same rules are in force.</summary>
internal readonly record struct RulePeriod(int From, int To, HarbourRules Rules);
