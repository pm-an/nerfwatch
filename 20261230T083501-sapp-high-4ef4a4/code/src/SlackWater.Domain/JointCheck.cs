namespace SlackWater.Domain;

public static class JointCheck
{
    /// <summary>Codes of every rule broken by visits that are planned at the same time, each at most once.</summary>
    public static IReadOnlyList<string> CheckTogether(
        this IVisitPlanner planner,
        HarbourState state,
        IReadOnlyList<(Visit Visit, Slot Slot)> plans)
    {
        var stays = plans.Select(plan =>
            new PlannedStay(plan.Visit.CallId, plan.Slot.BerthCode, plan.Slot.Arrival, plan.Visit.Stay));
        var together = state with { PlannedStays = [.. state.PlannedStays, .. stays] };
        return
        [
            .. plans
                .SelectMany(plan => planner.Check(together, plan.Visit, plan.Slot.BerthCode, plan.Slot.Arrival))
                .Distinct(),
        ];
    }
}
