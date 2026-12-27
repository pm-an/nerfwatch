namespace SlackWater.Domain;

public interface IDayPlanner
{
    /// <summary>The stays to add to the state, at most one per call.</summary>
    IReadOnlyList<PlannedStay> Plan(HarbourState state, IReadOnlyList<DayCall> calls);
}
