using SlackWater.Domain.Planning;

namespace SlackWater.Domain;

public static class ClosureEffect
{
    /// <summary>The planned stays that need a new plan because the closure overlaps one of their transits.</summary>
    public static IEnumerable<PlannedStay> AffectedStays(Closure closure, IEnumerable<HarbourRules> rules, IEnumerable<PlannedStay> stays)
    {
        var history = new RulesHistory(rules);
        var closed = Period.Of(closure);
        return stays.Where(stay => history.TimesOf(stay).TransitOverlaps(closed));
    }
}
