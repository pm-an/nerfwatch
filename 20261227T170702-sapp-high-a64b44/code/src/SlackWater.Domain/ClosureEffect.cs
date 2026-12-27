namespace SlackWater.Domain;

/// <summary>What a new closure does to the plan.</summary>
public static class ClosureEffect
{
    /// <summary>The ids of the planned calls with a transit during the closure.</summary>
    public static IReadOnlySet<Guid> AffectedCalls(HarbourState state, Closure closure)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(closure);
        return new HarbourRuleBook(state).CallsInTransitDuring(new Period(closure.From.UtcTicks, closure.To.UtcTicks)).ToHashSet();
    }
}
